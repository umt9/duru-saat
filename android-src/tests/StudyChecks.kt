package com.flipqlo.screensaver

import java.util.Calendar

fun main() {
    var passed = 0
    fun test(title: String, body: () -> Unit) {
        body()
        println("PASS $title")
        passed++
    }
    for (m in listOf(1, 17, 25, 45, 60, 1440)) test("countdown $m minutes and single completion") {
        val c = Measurement(m * 60)
        c.start(1200L)
        val end = c.deadline
        check(c.seconds(1200L) == m * 60 && c.seconds(end - 1) == 1)
        check(!c.complete(end - 1) && c.complete(end) && !c.complete(end + 1))
        c.start(end + 10)
        check(c.seconds(end + 10) == 0 && c.finished && !c.running && c.next(end + 10) == null)
    }
    test("pause for five minutes after ten minutes") {
        val down = Measurement(1500)
        val up = Measurement(0)
        for (item in listOf(down, up)) {
            item.start(0)
            item.pause(600000)
            check(item.next(900000) == null)
            item.start(900000)
        }
        check(down.seconds(900000) == 900 && up.seconds(900000) == 600)
        check(down.seconds(901000) == 899 && up.seconds(901000) == 601)
    }
    test("resume after process recreation") {
        val c = Measurement(1500)
        c.start(200)
        c.pause(1150)
        c.start(5000)
        val restored = Measurement(1500, c.accumulated, c.anchor, c.started)
        check(restored.next(5000) == 50L && restored.seconds(5050) == 1499)
        check(restored.complete(2000000) && !restored.complete(2001000))
    }
    test("stopwatch upper bound") {
        val c = Measurement(0)
        c.start(0)
        check(c.complete(360000000L) && c.seconds(360000000L) == 359999)
    }
    test("hour transition in both directions") {
        val display = ClockEngine()
        listOf(3599 to "5959", 3600 to "010000", 86400 to "240000", 359999 to "995959", 0 to "0000").forEach { (seconds, expected) ->
            display.tick(seconds)
            check(display.currentDigits.take(display.digitCount).joinToString("") == expected)
        }
    }
    test("midnight") {
        val c = ClockEngine(showSeconds = true)
        val day = Calendar.getInstance().apply { set(2026, 11, 31, 23, 59, 59) }
        c.tick(null, day)
        check(c.currentDigits.joinToString("") == "235959")
        day.add(Calendar.SECOND, 1)
        check(c.tick(null, day) && c.currentDigits.all { it == 0 })
    }
    test("second and minute boundaries") {
        check(DisplayPolicy.untilClock(59999, false) == 1L)
        check(DisplayPolicy.untilClock(60000, false) == 60000L)
        check(DisplayPolicy.untilClock(60500, true) == 500L)
    }
    test("OLED shift stays bounded through 24 hours") {
        for (minute in 0 until 1440) {
            val time = minute * 60000L
            val (x,y) = DisplayPolicy.offset(time)
            check(x*x + y*y <= 4)
            check((DisplayPolicy.offset(time) != DisplayPolicy.offset(time + 60000L)) == (minute % 5 == 4))
        }
    }
    test("study mode independent of timer") {
        check(DisplayPolicy.awakeRemaining(0,0) == 0L && DisplayPolicy.awakeRemaining(4,0) == null)
        for (choice in 1..3) {
            val end = choice * 1800000L
            check(DisplayPolicy.awakeRemaining(choice, end-1) == 1L)
            check(DisplayPolicy.awakeRemaining(choice, end+1) == 0L)
        }
    }
    test("22 distinct optional keyboard shortcuts") {
        check((0..22).map(DisplayPolicy::shortcut).distinct().size == 23)
        check(DisplayPolicy.shortcut(8) == "Ctrl + Shift + F8")
    }
    println("$passed passed, 0 failed")
}
