extends Control
## SettingsPopup — cài đặt: âm lượng SFX, chất lượng đồ hoạ, tốc độ ngày, xoá save.
## Control + theme thuần, không .tscn (design/02 §3.3).

class_name SettingsPopup

var _vol_slider: HSlider = null
var _day_slider: HSlider = null
var _quality_btn: Button = null
var _vol_label: Label = null
var _day_label: Label = null

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.size = Vector2(1280, 720)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(440, 320)
	panel.position = Vector2(100, 30)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(24, 28, 40, 246)
	sb.border_color = Color8(120, 160, 200)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(6)
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 10)
	panel.add_child(v)

	var title := Label.new()
	title.text = "⚙ CÀI ĐẶT"
	title.add_theme_font_size_override("font_size", 15)
	title.add_theme_color_override("font_color", Color8(160, 200, 240))
	v.add_child(title)

	# --- âm lượng ---
	_vol_label = Label.new()
	_vol_label.add_theme_font_size_override("font_size", 11)
	v.add_child(_vol_label)
	_vol_slider = HSlider.new()
	_vol_slider.min_value = 0.0
	_vol_slider.max_value = 1.0
	_vol_slider.step = 0.05
	_vol_slider.value = Sfx.volume_scale
	_vol_slider.custom_minimum_size = Vector2(400, 36)
	_vol_slider.value_changed.connect(func(val):
		Sfx.volume_scale = val
		_vol_label.text = "Âm lượng: %d%%" % int(val * 100))
	v.add_child(_vol_slider)

	# --- chất lượng ---
	_quality_btn = Button.new()
	_quality_btn.custom_minimum_size = Vector2(400, 46)
	_quality_btn.text = _quality_text()
	_quality_btn.pressed.connect(func():
		Quality.cycle_tier()
		Quality.apply()
		_quality_btn.text = _quality_text())
	v.add_child(_quality_btn)

	# --- tốc độ ngày ---
	_day_label = Label.new()
	_day_label.add_theme_font_size_override("font_size", 11)
	v.add_child(_day_label)
	_day_slider = HSlider.new()
	_day_slider.min_value = 2.0
	_day_slider.max_value = 30.0
	_day_slider.step = 1.0
	_day_slider.value = TimeOfDay.day_seconds / 60.0
	_day_slider.custom_minimum_size = Vector2(400, 36)
	_day_slider.value_changed.connect(func(val):
		TimeOfDay.day_seconds = val * 60.0
		_day_label.text = "1 ngày game = %.0f phút thật" % val)
	v.add_child(_day_slider)

	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	v.add_child(row)
	var wipe := Button.new()
	wipe.text = "🗑 Xoá save"
	wipe.custom_minimum_size = Vector2(150, 46)
	wipe.pressed.connect(func():
		SaveMgr.erase("slot1")
		Sfx.play("hit", -4.0))
	row.add_child(wipe)
	var close := Button.new()
	close.text = "✕ Đóng"
	close.custom_minimum_size = Vector2(150, 46)
	close.pressed.connect(queue_free)
	row.add_child(close)

	_vol_label.text = "Âm lượng: %d%%" % int(Sfx.volume_scale * 100)
	_day_label.text = "1 ngày game = %.0f phút thật" % (TimeOfDay.day_seconds / 60.0)

func _quality_text() -> String:
	return "Đồ hoạ: %s (bấm để đổi)" % Quality.tier_name()
