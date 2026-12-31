package com.flipqlo.screensaver

import android.app.AlarmManager
import android.app.Application
import android.app.PendingIntent
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.media.AudioManager
import android.media.ToneGenerator
import android.os.Handler
import android.os.Looper
import android.os.SystemClock
import android.provider.Settings
import android.view.KeyEvent

internal class StudyApp : Application() {
    val prefs by lazy { ClockPreferences(this) }
    private val store by lazy { getSharedPreferences("measurement", MODE_PRIVATE) }
    private val handler = Handler(Looper.getMainLooper())
    private val alarm by lazy { getSystemService(ALARM_SERVICE) as AlarmManager }
    private val event by lazy {
        PendingIntent.getBroadcast(this, 1, Intent(this, TimerReceiver::class.java), PendingIntent.FLAG_IMMUTABLE)
    }
    private val due = Runnable { checkDeadline() }
    private var boot = 0
    var mode = Mode.CLOCK
        private set
    lateinit var timer: Measurement
        private set
    lateinit var watch: Measurement
        private set
    val active get() = when (mode) { Mode.TIMER -> timer; Mode.WATCH -> watch; else -> null }
    val listeners = mutableSetOf<() -> Unit>()

    override fun onCreate() {
        super.onCreate()
        boot = Settings.Global.getInt(contentResolver, Settings.Global.BOOT_COUNT, -1)
        if (boot >= 0 && store.getInt("boot", -2) != boot) store.edit().clear().apply()
        fun restore(key: String, duration: Int) = Measurement(duration,
            store.getLong(key, 0), store.getLong(key + "At", -1), store.getBoolean(key + "Started", false))
        timer = restore("timer", prefs.minutes * 60)
        watch = restore("watch", 0)
        mode = Mode.entries.getOrElse(store.getInt("mode", 0)) { Mode.CLOCK }
        if (active?.running == true) checkDeadline()
    }

    fun select(next: Mode) {
        if (next == mode) return
        checkDeadline()
        active?.pause(SystemClock.elapsedRealtime())
        mode = next
        changed()
    }

    fun setMinutes(minutes: Int) {
        if (timer.started || minutes !in 1..1440 || prefs.minutes == minutes) return
        prefs.minutes = minutes
        timer = Measurement(minutes * 60)
        changed()
    }

    fun reset() {
        when (mode) {
            Mode.TIMER -> timer = Measurement(prefs.minutes * 60)
            Mode.WATCH -> watch = Measurement(0)
            else -> return
        }
        changed()
    }

    fun toggle() {
        val state = active ?: return
        checkDeadline()
        if (state.finished) return
        val now = SystemClock.elapsedRealtime()
        if (state.running) state.pause(now) else state.start(now)
        changed()
    }

    fun checkDeadline() {
        val state = active ?: return
        if (!state.running) return
        val now = SystemClock.elapsedRealtime()
        val deadline = state.deadline
        if (!state.complete(now)) {
            handler.removeCallbacks(due)
            handler.postDelayed(due, state.deadline - now)
            return
        }
        changed()
        if (mode == Mode.TIMER && prefs.chime && now - deadline < 60000L) playTone()
    }

    private fun playTone() {
        runCatching {
            val tone = ToneGenerator(AudioManager.STREAM_NOTIFICATION, 70)
            tone.startTone(ToneGenerator.TONE_PROP_ACK, 300)
            handler.postDelayed({ tone.release() }, 650L)
        }
    }

    fun changed() {
        store.edit().putInt("boot", boot).putInt("mode", mode.ordinal)
            .putLong("timer", timer.accumulated).putLong("timerAt", timer.anchor).putBoolean("timerStarted", timer.started)
            .putLong("watch", watch.accumulated).putLong("watchAt", watch.anchor).putBoolean("watchStarted", watch.started).apply()
        handler.removeCallbacks(due)
        alarm.cancel(event)
        val state = active
        if (state != null && state.running) {
            handler.postDelayed(due, (state.deadline - SystemClock.elapsedRealtime()).coerceAtLeast(1L))
            if (mode == Mode.TIMER && prefs.chime) {
                // Foreground timing is independent of Android's inexact background alarm.
                alarm.setAndAllowWhileIdle(AlarmManager.ELAPSED_REALTIME_WAKEUP, state.deadline, event)
            }
        }
        listeners.toList().forEach { it() }
    }

    fun matches(event: KeyEvent): Boolean {
        val index = prefs.key
        if (index == 0 || event.keyCode != KeyEvent.KEYCODE_F1 + (index - 1) % 11) return false
        val modifiers = KeyEvent.META_CTRL_ON or (if (index <= 11) KeyEvent.META_SHIFT_ON else KeyEvent.META_ALT_ON)
        return event.hasModifiers(modifiers)
    }
}

class TimerReceiver : BroadcastReceiver() {
    override fun onReceive(context: Context, intent: Intent) {
        (context.applicationContext as StudyApp).checkDeadline()
    }
}
