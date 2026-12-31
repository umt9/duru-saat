package com.flipqlo.screensaver

import android.content.Context

internal class ClockPreferences(context: Context) {
    private val store = context.getSharedPreferences("clock", Context.MODE_PRIVATE)
    var night: Boolean
        get() = store.getBoolean("night", false)
        set(value) { store.edit().putBoolean("night", value).apply() }
    var shift: Boolean
        get() = store.getBoolean("shift", false)
        set(value) { store.edit().putBoolean("shift", value).apply() }
    var allScreens: Boolean
        get() = store.getBoolean("screens", true)
        set(value) { store.edit().putBoolean("screens", value).apply() }
    var size: Int
        get() = store.getInt("size", 1).coerceIn(0, 2)
        set(value) { store.edit().putInt("size", value).apply() }
    var study: Int
        get() = store.getInt("study", 4).coerceIn(0, 4)
        set(value) { store.edit().putInt("study", value).apply() }
    var key: Int
        get() = store.getInt("key", 0).coerceIn(0, 22)
        set(value) { store.edit().putInt("key", value).apply() }
    var chime: Boolean
        get() = store.getBoolean("chime", false)
        set(value) { store.edit().putBoolean("chime", value).apply() }
    var minutes: Int
        get() = store.getInt("minutes", 25).coerceIn(1, 1440)
        set(value) { store.edit().putInt("minutes", value).apply() }

    var showSeconds: Boolean
        get() = store.getBoolean("seconds", false)
        set(value) { store.edit().putBoolean("seconds", value).apply() }
    var showDate: Boolean
        get() = store.getBoolean("date", false)
        set(value) { store.edit().putBoolean("date", value).apply() }
    var dateFormat: Int
        get() = store.getInt("date_format", 0).coerceIn(0, 2)
        set(value) { store.edit().putInt("date_format", value).apply() }
    var brightness: Int
        get() = store.getInt("brightness", 35).coerceIn(10, 100)
        set(value) { store.edit().putInt("brightness", value).apply() }
}
