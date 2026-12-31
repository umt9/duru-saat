package com.flipqlo.screensaver

import android.app.Activity
import android.app.AlertDialog
import android.content.Intent
import android.graphics.Color
import android.graphics.Typeface
import android.graphics.drawable.GradientDrawable
import android.os.Build
import android.os.Bundle
import android.text.InputFilter
import android.text.InputType
import android.view.Gravity
import android.view.KeyEvent
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.view.WindowInsets
import android.widget.*

class SettingsActivity : Activity() {
    private val app get() = application as StudyApp
    private val prefs get() = app.prefs
    private lateinit var preview: FlipClockView
    private lateinit var tabs: LinearLayout
    private lateinit var tools: LinearLayout
    private lateinit var start: Button
    private lateinit var tip: TextView
    private var launching = false
    private val onChange: () -> Unit = { refresh() }
    private val white = Color.rgb(242, 242, 242)
    private val muted = Color.rgb(176, 176, 176)
    private val surface = Color.rgb(31, 31, 31)
    private val presets = listOf(25, 45, 60)

    private fun dp(n: Int) = (n * resources.displayMetrics.density + .5f).toInt()
    private fun row(top: Int = 0) = LinearLayout.LayoutParams(MATCH_PARENT, WRAP_CONTENT).apply { topMargin = dp(top) }
    private fun piece() = LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f)
    private fun box(color: Int, radius: Int = 12) = GradientDrawable().apply {
        setColor(color)
        cornerRadius = dp(radius).toFloat()
    }
    private fun column() = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
    private fun line() = LinearLayout(this).apply { gravity = Gravity.CENTER_VERTICAL }
    private fun label(title: String, size: Float = 15f, color: Int = white) = TextView(this).apply {
        text = title
        textSize = size
        setTextColor(color)
    }
    private fun action(title: String, bright: Boolean = false, perform: () -> Unit) = Button(this).apply {
        text = title
        isAllCaps = false
        textSize = 14f
        minWidth = 0
        minimumWidth = 0
        minimumHeight = dp(48)
        setPadding(dp(4), dp(8), dp(4), dp(8))
        background = box(if (bright) white else surface)
        setTextColor(if (bright) Color.BLACK else white)
        setOnClickListener { perform() }
    }

    private fun options(labels: List<String>, selected: Int, choose: (Int) -> Unit) = line().apply {
        background = box(surface)
        setPadding(dp(3), dp(3), dp(3), dp(3))
        labels.forEachIndexed { index, title ->
            val button = action(title) { choose(index) }
            button.background = box(if (selected == index) Color.rgb(68, 68, 68) else surface, 10)
            button.setTextColor(if (selected == index) white else muted)
            button.isSelected = index == selected
            if (index == selected) button.setTypeface(null, Typeface.BOLD)
            if (Build.VERSION.SDK_INT >= 26) button.setAutoSizeTextTypeUniformWithConfiguration(
                10, 14, 1, android.util.TypedValue.COMPLEX_UNIT_SP)
            button.maxLines = 1
            addView(button, piece())
        }
    }

    private fun toggle(title: String, value: Boolean, change: (Boolean) -> Unit) = Switch(this).apply {
        text = title
        textSize = 15f
        minimumHeight = dp(50)
        setTextColor(white)
        switchPadding = dp(12)
        isChecked = value
        setOnCheckedChangeListener { _, enabled -> change(enabled) }
    }

    private fun choice(title: String, items: List<String>, selected: Int, change: (Int) -> Unit) =
        action("") {}.apply {
            setOnClickListener {
            AlertDialog.Builder(this@SettingsActivity).setTitle(title)
                .setSingleChoiceItems(items.toTypedArray(), selected) { dialog, which ->
                    change(which)
                    dialog.dismiss()
                    text = title + "   ·   " + items[which] + "   ▾"
                }.setNegativeButton("Vazgeç", null).show()
            }
            text = title + "   ·   " + items[selected] + "   ▾"
            gravity = Gravity.START or Gravity.CENTER_VERTICAL
            setPadding(dp(14), dp(10), dp(12), dp(10))
        }


    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val content = column().apply { setPadding(dp(18), dp(18), dp(18), dp(28)) }
        val scroll = ScrollView(this).apply {
            setBackgroundColor(Color.rgb(15, 15, 15))
            isFillViewport = true
            addView(content)
            setOnApplyWindowInsetsListener { view, insets ->
                if (Build.VERSION.SDK_INT >= 30) {
                    val edges = insets.getInsets(WindowInsets.Type.systemBars() or WindowInsets.Type.displayCutout())
                    view.setPadding(edges.left, edges.top, edges.right, edges.bottom)
                } else {
                    @Suppress("DEPRECATION")
                    view.setPadding(insets.systemWindowInsetLeft, insets.systemWindowInsetTop,
                        insets.systemWindowInsetRight, insets.systemWindowInsetBottom)
                }
                insets
            }
        }
        setContentView(scroll)
        content.addView(label("Duru Saat", 28f).apply { setTypeface(null, Typeface.BOLD) })
        tabs = column()
        content.addView(tabs, row(14))
        preview = FlipClockView(this)
        content.addView(preview, LinearLayout.LayoutParams(MATCH_PARENT, dp(154)).apply { topMargin = dp(12) })
        tools = column()
        content.addView(tools, row(8))
        start = action("Saati göster", true) { launch() }.apply { textSize = 17f }
        content.addView(start, row(10))
        tip = label("", 13f, muted)
        content.addView(tip, row(10))
        content.addView(label("Görünüm", 18f).apply { setTypeface(null, Typeface.BOLD) }, row(22))
        content.addView(toggle("Gece modu", prefs.night) { prefs.night = it; preview.bind(app.mode) }, row())
        content.addView(toggle("OLED için piksel kaydırma", prefs.shift) { prefs.shift = it }, row())
        content.addView(choice("Saat boyutu", listOf("Küçük", "Normal", "Büyük"), prefs.size) {
            prefs.size = it
            preview.bind(app.mode)
        }, row(5))
        val brightness = label(getString(R.string.brightness, prefs.brightness))
        content.addView(brightness, row(16))
        content.addView(SeekBar(this).apply {
            max = 90
            progress = prefs.brightness - 10
            minimumHeight = dp(48)
            contentDescription = brightness.text
            setOnSeekBarChangeListener(object : SeekBar.OnSeekBarChangeListener {
                override fun onStartTrackingTouch(bar: SeekBar) = Unit
                override fun onStopTrackingTouch(bar: SeekBar) = Unit
                override fun onProgressChanged(bar: SeekBar, progress: Int, fromUser: Boolean) {
                    if (!fromUser) return
                    prefs.brightness = progress + 10
                    brightness.text = getString(R.string.brightness, prefs.brightness)
                    bar.contentDescription = brightness.text
                }
            })
        }, row())
        content.addView(choice("Ders modu", listOf("Kapalı", "30 dakika", "60 dakika", "90 dakika", "Süresiz"), prefs.study) {
            prefs.study = it
        }, row(8))
        content.addView(label("Tam ekranda ekranın açık kalma süresidir. Sayacı durdurmaz.", 13f, muted), row(8))
        content.addView(choice("Ekran", listOf("Tüm ekranlar", "Yalnızca cihaz"), if (prefs.allScreens) 0 else 1) {
            prefs.allScreens = it == 0
        }, row(14))
        content.addView(choice("Klavye kısayolu", (0..22).map(DisplayPolicy::shortcut), prefs.key) {
            prefs.key = it
        }, row(8))
        content.addView(label("Harici klavyede uygulama açıkken çalışır. Telefonda hızlı başlatmak için Duru Saat simgesine uzun bas.", 13f, muted), row(10))
        if (savedInstanceState == null && intent.flags and Intent.FLAG_ACTIVITY_LAUNCHED_FROM_HISTORY == 0)
            handleShortcut(intent)
    }

    private fun refresh() {
        tabs.removeAllViews()
        tabs.addView(options(Mode.entries.map { it.label }, app.mode.ordinal) { app.select(Mode.entries[it]) })
        preview.bind(app.mode)
        tools.removeAllViews()
        val state = app.active
        if (state == null) {
            val format = choice("Tarih biçimi", resources.getStringArray(R.array.date_examples).toList(), prefs.dateFormat) {
                prefs.dateFormat = it
                preview.bind(app.mode)
            }
            format.visibility = if (prefs.showDate) View.VISIBLE else View.GONE
            tools.addView(toggle("Saniyeleri göster", prefs.showSeconds) { prefs.showSeconds = it; preview.bind(app.mode) }, row())
            tools.addView(toggle("Tarihi göster", prefs.showDate) {
                prefs.showDate = it
                format.visibility = if (it) View.VISIBLE else View.GONE
                preview.bind(app.mode)
            }, row())
            tools.addView(format, row())
            start.text = "Saati göster"
            tip.text = "Tam ekrandan dönmek için saate çift dokun."
        } else {
            if (app.mode == Mode.TIMER) {
                if (!state.started) {
                    val chosen = presets.indexOf(prefs.minutes).let { if (it == -1) 3 else it }
                    tools.addView(options(listOf("25 dk", "45 dk", "60 dk", if (chosen == 3) "${prefs.minutes} dk" else "Özel"), chosen) {
                        if (it == 3) customDuration() else app.setMinutes(presets[it])
                    }, row())
                }
                tools.addView(toggle("Süre bitince ses çal", prefs.chime) { prefs.chime = it; app.changed() }, row())
            }
            if (state.started) {
                val controls = line()
                if (!state.finished) controls.addView(action(if (state.running) "Duraklat" else "Sürdür") { app.toggle() }, piece())
                controls.addView(action("Sıfırla") {
                    AlertDialog.Builder(this).setMessage("Ölçüm sıfırlansın mı?")
                        .setNegativeButton("Vazgeç", null).setPositiveButton("Sıfırla") { _, _ -> app.reset() }.show()
                }, piece().apply { if (!state.finished) marginStart = dp(8) })
                tools.addView(controls)
            }
            start.text = when {
                state.finished -> "Süre doldu"
                state.started -> "Tam ekran"
                else -> "Başlat"
            }
            tip.text = "Tam ekranda tek dokunuşla duraklat veya sürdür. Çift dokunuşla panele dön. Sekme değişince ölçüm duraklar."
        }
        start.isEnabled = state?.finished != true
        start.alpha = if (start.isEnabled) 1f else 0.55f
    }

    private fun customDuration() {
        val input = EditText(this).apply {
            inputType = InputType.TYPE_CLASS_NUMBER
            filters = arrayOf(InputFilter.LengthFilter(4))
            setText(prefs.minutes.toString())
            selectAll()
        }
        val dialog = AlertDialog.Builder(this).setTitle("Özel süre (dakika)").setView(input)
            .setNegativeButton("Vazgeç", null).setPositiveButton("Seç", null).show()
        dialog.getButton(AlertDialog.BUTTON_POSITIVE).setOnClickListener {
            val minutes = input.text.toString().toIntOrNull()
            if (minutes == null || minutes !in 1..1440) input.error = "1–1440 dakika gir."
            else { app.setMinutes(minutes); dialog.dismiss() }
        }
    }

    private fun launch() {
        app.checkDeadline()
        if (launching || app.active?.finished == true) return
        launching = true
        if (app.active?.started == false) app.toggle()
        startActivity(Intent(this, ClockActivity::class.java))
    }

    private fun handleShortcut(intent: Intent) {
        val selected = when (intent.action) {
            "com.umt9.durusaat.clock" -> Mode.CLOCK
            "com.umt9.durusaat.timer" -> Mode.TIMER
            "com.umt9.durusaat.watch" -> Mode.WATCH
            else -> return
        }
        app.select(selected)
        launch()
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        handleShortcut(intent)
    }

    override fun onKeyDown(keyCode: Int, event: KeyEvent): Boolean {
        if (app.matches(event)) {
            if (event.repeatCount == 0) launch()
            return true
        }
        if (keyCode == KeyEvent.KEYCODE_SPACE && app.active?.started == true) {
            if (event.repeatCount == 0) app.toggle()
            return true
        }
        return super.onKeyDown(keyCode, event)
    }

    override fun onStart() {
        super.onStart()
        app.checkDeadline()
        app.listeners.add(onChange)
        refresh()
        preview.start()
    }

    override fun onResume() {
        super.onResume()
        launching = false
    }

    override fun onStop() {
        app.listeners.remove(onChange)
        preview.stop()
        super.onStop()
    }
}
