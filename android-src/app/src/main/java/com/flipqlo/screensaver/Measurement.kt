package com.flipqlo.screensaver

enum class Mode(val label: String) { CLOCK("Saat"), TIMER("Zamanlayıcı"), WATCH("Kronometre") }

class Measurement(val duration: Int, elapsed: Long = 0, start: Long = -1, begun: Boolean = false) {
    val limit = if (duration == 0) 359999 else duration
    var accumulated = elapsed.coerceIn(0L, limit * 1000L)
        private set
    var anchor = start
        private set
    var started = begun
        private set
    val running get() = anchor >= 0
    val finished get() = accumulated == limit * 1000L
    val deadline get() = anchor + limit * 1000L - accumulated

    private fun elapsed(now: Long): Long =
        accumulated + if (running) (now - anchor).coerceAtLeast(0L) else 0L

    fun start(now: Long) {
        if (running || finished) return
        anchor = now
        started = true
    }

    fun pause(now: Long) {
        accumulated = elapsed(now).coerceAtMost(limit * 1000L)
        anchor = -1
    }

    fun complete(now: Long): Boolean {
        if (!running || now < deadline) return false
        pause(now)
        return true
    }

    fun seconds(now: Long): Int {
        val whole = (elapsed(now) / 1000L).coerceAtMost(limit.toLong()).toInt()
        return if (duration == 0) whole else duration - whole
    }

    fun next(now: Long): Long? = if (running) 1000L - elapsed(now) % 1000L else null
}

object DisplayPolicy {
    const val shiftPeriod = 300000L
    private val offsets = listOf(0 to 0, 1 to -1, 2 to 0, 1 to 1, 0 to 2, -1 to 1, -2 to 0, -1 to -1, 0 to -2)
    fun offset(elapsed: Long) = offsets[(elapsed / shiftPeriod % offsets.size).toInt()]
    fun untilClock(now: Long, seconds: Boolean): Long {
        val interval = if (seconds) 1000L else 60000L
        return interval - now % interval
    }
    fun awakeRemaining(choice: Int, elapsed: Long): Long? = when (choice) {
        0 -> 0L
        4 -> null
        else -> (choice * 1800000L - elapsed).coerceAtLeast(0)
    }
    fun shortcut(index: Int): String = if (index == 0) "Kapalı"
        else "Ctrl + " + (if (index <= 11) "Shift" else "Alt") + " + F" + ((index - 1) % 11 + 1)
}
