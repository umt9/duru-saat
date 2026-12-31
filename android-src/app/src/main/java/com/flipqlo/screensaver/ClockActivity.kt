package com.flipqlo.screensaver

import android.app.Activity
import android.app.Presentation
import android.content.Context
import android.hardware.display.DisplayManager
import android.os.Build
import android.os.Bundle
import android.os.SystemClock
import android.service.dreams.DreamService
import android.view.*

class ClockActivity : Activity() {
    private val state get() = application as StudyApp
    private lateinit var clock: FlipClockView
    private lateinit var screens: ExtraScreens
    private var origin = 0L
    private val expire = Runnable { updatePower() }
    private val redraw: () -> Unit = {
        clock.bind(state.mode, true, origin)
        screens.refresh()
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        origin = savedInstanceState?.getLong("origin") ?: SystemClock.elapsedRealtime()
        window.attributes = window.attributes.apply { screenBrightness = state.prefs.brightness / 100f }
        clock = FlipClockView(this)
        val gesture = GestureDetector(this, object : GestureDetector.SimpleOnGestureListener() {
            override fun onDown(e: MotionEvent) = true
            override fun onSingleTapConfirmed(e: MotionEvent): Boolean {
                if (!isFinishing && hasWindowFocus() && state.active != null) clock.performClick()
                return true
            }
            override fun onDoubleTap(e: MotionEvent): Boolean {
                finish()
                return true
            }
        })
        clock.setOnClickListener { if (state.active == null) finish() else state.toggle() }
        clock.setOnTouchListener { _, event -> gesture.onTouchEvent(event); true }
        setContentView(clock)
        screens = ExtraScreens(this, clock, false, origin)
        hideBars(window)
    }

    private fun updatePower() {
        clock.removeCallbacks(expire)
        val left = DisplayPolicy.awakeRemaining(state.prefs.study, SystemClock.elapsedRealtime() - origin)
        clock.keepScreenOn = left == null || left > 0
        if (left != null && left > 0) clock.postDelayed(expire, left)
    }

    override fun onSaveInstanceState(outState: Bundle) {
        outState.putLong("origin", origin)
        super.onSaveInstanceState(outState)
    }

    override fun onWindowFocusChanged(hasFocus: Boolean) {
        super.onWindowFocusChanged(hasFocus)
        if (hasFocus) hideBars(window)
    }

    override fun onKeyDown(keyCode: Int, event: KeyEvent): Boolean {
        if (state.matches(event) || keyCode == KeyEvent.KEYCODE_ESCAPE) {
            if (event.repeatCount == 0) finish()
            return true
        }
        if (keyCode == KeyEvent.KEYCODE_SPACE && state.active != null) {
            if (event.repeatCount == 0) state.toggle()
            return true
        }
        return super.onKeyDown(keyCode, event)
    }

    override fun onStart() {
        super.onStart()
        state.checkDeadline()
        state.listeners.add(redraw)
        clock.bind(state.mode, true, origin)
        clock.start()
        screens.start()
        updatePower()
    }

    override fun onStop() {
        state.listeners.remove(redraw)
        screens.stop()
        clock.stop()
        clock.removeCallbacks(expire)
        clock.keepScreenOn = false
        super.onStop()
    }
}

@Suppress("DEPRECATION")
private fun hideBars(window: Window) {
    if (Build.VERSION.SDK_INT >= 30) {
        window.setDecorFitsSystemWindows(false)
        window.insetsController?.apply {
            systemBarsBehavior = WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
            hide(WindowInsets.Type.systemBars())
        }
    } else {
        window.decorView.systemUiVisibility = View.SYSTEM_UI_FLAG_FULLSCREEN or
            View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
    }
}

// Android controls when a configured screen saver starts. Never show a study timer here.
class DuruDream : DreamService() {
    private lateinit var face: FlipClockView
    private lateinit var screens: ExtraScreens
    override fun onAttachedToWindow() {
        super.onAttachedToWindow()
        isInteractive = false
        isFullscreen = true
        isScreenBright = false
        val origin = SystemClock.elapsedRealtime()
        face = FlipClockView(this)
        face.bind(Mode.CLOCK, true, origin)
        setContentView(face)
        screens = ExtraScreens(this, face, true, origin)
    }

    override fun onDreamingStarted() {
        super.onDreamingStarted()
        face.start()
        screens.start()
    }

    override fun onDreamingStopped() {
        screens.stop()
        face.stop()
        super.onDreamingStopped()
    }
}

private class ExtraScreens(
    private val context: Context, private val main: View,
    private val automatic: Boolean, private val origin: Long
) : DisplayManager.DisplayListener {
    private val manager = context.getSystemService(Context.DISPLAY_SERVICE) as DisplayManager
    private val app get() = context.applicationContext as StudyApp
    private val windows = mutableMapOf<Int, Presentation>()
    private val mode get() = if (automatic) Mode.CLOCK else app.mode
    private var listening = false

    fun start() {
        if (listening || (!automatic && !app.prefs.allScreens)) return
        listening = true
        manager.registerDisplayListener(this, null)
        main.post { if (listening) manager.getDisplays(DisplayManager.DISPLAY_CATEGORY_PRESENTATION).forEach { add(it) } }
    }

    fun stop() {
        if (listening) manager.unregisterDisplayListener(this)
        listening = false
        windows.values.toList().forEach { it.dismiss() }
        windows.clear()
    }

    fun refresh() {
        windows.values.forEach { (it.window?.decorView?.tag as? FlipClockView)?.bind(mode, true, origin) }
    }

    private fun add(display: Display) {
        val id = display.displayId
        if (!listening || !display.isValid || id == main.display?.displayId || id in windows) return
        try {
            val screen = Presentation(context, display)
            val face = if (app.prefs.allScreens) FlipClockView(screen.context) else null
            screen.setContentView(face ?: View(screen.context).apply { setBackgroundColor(android.graphics.Color.BLACK) })
            screen.window?.apply {
                decorView.tag = face
                clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
                hideBars(this)
            }
            screen.setOnDismissListener {
                face?.stop()
                if (windows[id] === screen) windows.remove(id)
            }
            screen.show()
            windows[id] = screen
            face?.bind(mode, true, origin)
            face?.start()
        } catch (_: WindowManager.InvalidDisplayException) {
            // The cable can be removed between enumeration and show().
        } catch (_: WindowManager.BadTokenException) {
            // Some devices reserve the presentation display for system windows.
        }
    }

    override fun onDisplayAdded(id: Int) {
        manager.getDisplays(DisplayManager.DISPLAY_CATEGORY_PRESENTATION).firstOrNull { it.displayId == id }?.let { add(it) }
    }

    override fun onDisplayRemoved(id: Int) { windows.remove(id)?.dismiss() }
    override fun onDisplayChanged(id: Int) {
        if (windows[id]?.isShowing != true) {
            windows.remove(id)
            onDisplayAdded(id)
        }
    }
}
