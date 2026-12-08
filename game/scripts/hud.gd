extends Control
## HUD — bảng điều khiển cảm ứng tối giản (design/02 §5): D-pad, Sổ nhân vật, Lưu/Tải,
## chu kỳ chất lượng, nhãn giờ. Mục tiêu chạm ≥ 48 dp.

var player: Player = null
var camera: FreeCamera2D = null
var sheet: CharacterSheet = null

var _time_label: Label = null
var _toast_label: Label = null
var _toast_timer := 0.0
var _quest_label: Label = null
var _quest_accum := 0.0
var _hint_step := 0                 # gợi ý tân thủ (3 toast đầu game)
var _hint_t := 0.0
var _hp_bar: ColorRect = null
var _tuvi_bar: ColorRect = null
var _hp_label: Label = null
var _tuvi_label: Label = null
var _skill_btn: Button = null

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE      # chỉ nút mới ăn chạm
	_build_top_bar()
	_build_dpad()
	_build_toast()
	_build_status_bars()
	_build_quest_tracker()
	_build_minimap()
	GameState.quest_completed.connect(func(q):
		toast("Hoàn thành nhiệm vụ: " + str(q.get("name", ""))))
	GameState.achievement_unlocked.connect(func(a):
		toast("🏆 Mở khoá thành tựu: " + str(a.get("name", "")))
		Sfx.play("quest"))

func setup(p: Player, cam: FreeCamera2D, s: CharacterSheet) -> void:
	player = p
	camera = cam
	sheet = s

func _process(delta: float) -> void:
	if _time_label:
		var h := TimeOfDay.hour
		var icon := "☀" if h >= 6.0 and h < 16.5 else ("🌅" if h < 19.5 else "🌙")
		_time_label.text = "%s Giờ %s · Mùa thu · %s · %d chunk" % [
			icon, TimeOfDay.hour_label(), Quality.tier_name(), World.chunk_count()]
	# thanh Khí huyết / Tu vi + hồi chiêu kỹ năng
	if _hp_bar and GameState.active:
		var c := GameState.active
		var kh := float(c.stats.get("khi_huyet", 100))
		var khm := maxf(1.0, float(c.stats.get("khi_huyet_max", 100)))
		_hp_bar.size.x = 150.0 * clampf(kh / khm, 0.0, 1.0)
		_hp_label.text = "Khí huyết %d/%d" % [int(kh), int(khm)]
		var r := ContentDB.realm(c.realm_id)
		var need := maxf(1.0, float(r.get("tu_vi_per_tier", 300)))
		_tuvi_bar.size.x = 150.0 * clampf(c.tu_vi / need, 0.0, 1.0)
		if c.tu_vi >= need:
			_tuvi_label.text = "Tu vi %d/%d · %s · ⚡SẴN SÀNG ĐỘT PHÁ!" % [int(c.tu_vi), int(need), c.realm_label()]
		else:
			_tuvi_label.text = "Tu vi %d/%d · %s" % [int(c.tu_vi), int(need), c.realm_label()]
	if _skill_btn and player:
		if player.skill_cd <= 0.05:
			_skill_btn.text = "⚡"
		else:
			_skill_btn.text = str(int(ceil(player.skill_cd)))
	if _toast_timer > 0.0:
		_toast_timer -= delta
		if _toast_timer <= 0.0 and _toast_label:
			_toast_label.visible = false
	_quest_accum += delta
	# gợi ý tân thủ — 3 toast cách nhau ~8s
	if _hint_step < 3:
		_hint_t += delta
		if _hint_t >= 2.5 + _hint_step * 8.0:
			_hint_t = 0.0
			toast(["Vuốt 1 ngón ngắm cảnh · Chụm 2 ngón để zoom",
				"Nhặt Linh Thạch / Linh Thảo quanh làng (xem tracker bên trái)",
				"Lò 🔥 (E) luyện đan · 🛒 (R) mua bán · F7 độ kiếp · J chém"][_hint_step])
			_hint_step += 1
	if _quest_accum >= 1.0 and _quest_label:
		_quest_accum = 0.0
		var lines := PackedStringArray(["— NHIỆM VỤ 📒 —"])
		for q in GameState.active_quests():
			lines.append("• %s  (%s)" % [str(q.name), str(q.progress)])
		_quest_label.text = "\n".join(lines)
	# minimap vẽ lại 4 lần/giây (tự _process bên minimap)

func toast(msg: String) -> void:
	if _toast_label == null:
		return
	_toast_label.text = msg
	_toast_label.visible = true
	_toast_timer = 2.2

# --- Xây UI bằng code (không asset; thay bằng theme pixel khi có art) ---

func _make_button(text: String, size: Vector2) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = size
	b.pressed.connect(func(): Sfx.play("click", -6.0))
	return b

func _build_top_bar() -> void:
	var top := HBoxContainer.new()
	top.set_anchors_preset(Control.PRESET_TOP_LEFT)
	top.offset_left = 12
	top.offset_top = 10
	top.offset_right = 628
	top.offset_bottom = 58
	top.mouse_filter = Control.MOUSE_FILTER_PASS
	add_child(top)

	_time_label = Label.new()
	_time_label.text = "Giờ 08:00"
	_time_label.add_theme_font_size_override("font_size", 12)
	_time_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_time_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	top.add_child(_time_label)

	var b_sheet := _make_button("Sổ (TAB)", Vector2(84, 48))
	b_sheet.pressed.connect(func():
		if sheet:
			sheet.toggle())
	top.add_child(b_sheet)

	var b_save := _make_button("Lưu (F5)", Vector2(84, 48))
	b_save.pressed.connect(func():
		SaveMgr.save_game("slot1")
		toast("Đã lưu vào slot 1"))
	top.add_child(b_save)

	var b_load := _make_button("Tải (F9)", Vector2(84, 48))
	b_load.pressed.connect(func():
		if SaveMgr.load_game("slot1") == OK:
			toast("Đã tải slot 1")
		else:
			toast("Chưa có save"))
	top.add_child(b_load)

	var b_q := _make_button("Chất lượng", Vector2(96, 48))
	b_q.pressed.connect(func():
		Quality.cycle_tier()
		toast("Chất lượng: " + Quality.tier_name()))
	top.add_child(b_q)

	var b_vfx := _make_button("VFX ▶", Vector2(84, 48))
	b_vfx.pressed.connect(func():
		var vfx_name := _next_vfx()
		if player:
			VfxLibrary.play(player.get_parent(), vfx_name, player.global_position + Vector2(0, -30))
			toast("VFX: " + vfx_name))
	top.add_child(b_vfx)

	var b_set := _make_button("⚙", Vector2(48, 48))
	b_set.pressed.connect(func():
		var pop := SettingsPopup.new()
		add_child(pop))
	top.add_child(b_set)

	var b_ach := _make_button("🏆", Vector2(48, 48))
	b_ach.pressed.connect(func():
		var pop := AchievementsPopup.new()
		add_child(pop))
	top.add_child(b_ach)

var _vfx_idx := -1

func _next_vfx() -> String:
	var names := VfxLibrary.names()
	if names.is_empty():
		return ""
	_vfx_idx = (_vfx_idx + 1) % names.size()
	return names[_vfx_idx]

func _build_dpad() -> void:
	var dpad := Control.new()
	dpad.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
	dpad.offset_left = 16
	dpad.offset_top = -168
	dpad.offset_right = 184
	dpad.offset_bottom = -12
	dpad.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(dpad)

	var mk := func(text: String, pos: Vector2, action: String):
		var b := _make_button(text, Vector2(52, 52))
		b.position = pos
		b.mouse_filter = Control.MOUSE_FILTER_STOP
		b.button_down.connect(func(): Input.action_press(action))
		b.button_up.connect(func(): Input.action_release(action))
		dpad.add_child(b)

	mk.call("↑", Vector2(56, 0), "move_up")
	mk.call("←", Vector2(0, 56), "move_left")
	mk.call("↓", Vector2(56, 56), "move_down")
	mk.call("→", Vector2(112, 56), "move_right")

	# nút quay camera về nhân vật (thay cho double-tap)
	var home := _make_button("⌂", Vector2(52, 52))
	home.position = Vector2(126, 0)
	home.pressed.connect(func():
		if camera:
			camera.recenter())
	dpad.add_child(home)

	# nút CHÉM — góc phải-dưới (phím J trên desktop)
	var atk := _make_button("Chém ⚔", Vector2(112, 68))
	atk.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
	atk.offset_left = -128
	atk.offset_top = -84
	atk.offset_right = -16
	atk.offset_bottom = -16
	atk.pressed.connect(func():
		if player:
			player.attack())
	add_child(atk)

	# nút KIẾM QUANG — phía trên nút chém (phím K), hiện số giây hồi chiêu
	_skill_btn = _make_button("⚡", Vector2(64, 64))
	_skill_btn.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
	_skill_btn.offset_left = -128
	_skill_btn.offset_top = -164
	_skill_btn.offset_right = -64
	_skill_btn.offset_bottom = -100
	_skill_btn.pressed.connect(func():
		if player:
			player.skill())
	add_child(_skill_btn)

func _build_toast() -> void:
	_toast_label = Label.new()
	_toast_label.set_anchors_preset(Control.PRESET_CENTER_TOP)
	_toast_label.offset_top = 64
	_toast_label.offset_bottom = 92
	_toast_label.offset_left = -140
	_toast_label.offset_right = 140
	_toast_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_toast_label.add_theme_font_size_override("font_size", 13)
	_toast_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_toast_label.visible = false
	add_child(_toast_label)

func _build_quest_tracker() -> void:
	_quest_label = Label.new()
	_quest_label.position = Vector2(12, 130)
	_quest_label.add_theme_font_size_override("font_size", 10)
	_quest_label.add_theme_color_override("font_color", Color(1.0, 0.96, 0.85, 0.92))
	_quest_label.mouse_filter = Control.MOUSE_FILTER_STOP    # chạm = mở nhật ký
	_quest_label.gui_input.connect(func(e):
		if (e is InputEventMouseButton and e.pressed) or (e is InputEventScreenTouch and e.pressed):
			add_child(QuestJournal.new()))
	add_child(_quest_label)

func _build_status_bars() -> void:
	# Khí huyết + Tu vi (design/02 §5) — ColorRect thuần, cập nhật mỗi frame
	_hp_label = _bar_label("Khí huyết", Vector2(12, 58))
	_hp_bg(Vector2(12, 72))
	_hp_bar = _bar_fill(Vector2(12, 72), Color8(206, 72, 62))
	_tuvi_label = _bar_label("Tu vi", Vector2(12, 88))
	_hp_bg(Vector2(12, 102))
	_tuvi_bar = _bar_fill(Vector2(12, 102), Color8(72, 168, 212))

func _bar_label(text: String, pos: Vector2) -> Label:
	var l := Label.new()
	l.text = text
	l.position = pos
	l.add_theme_font_size_override("font_size", 9)
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(l)
	return l

func _hp_bg(pos: Vector2) -> void:
	var bg := ColorRect.new()
	bg.color = Color8(18, 16, 24, 210)
	bg.position = pos
	bg.size = Vector2(150, 12)
	bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(bg)

func _bar_fill(pos: Vector2, color: Color) -> ColorRect:
	var f := ColorRect.new()
	f.color = color
	f.position = pos
	f.size = Vector2(150, 12)
	f.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(f)
	return f

func _build_minimap() -> void:
	var mm := Minimap.new()
	mm.player = player
	mm.position = Vector2(640 - 96 - 12, 66)     # dưới top bar, sát mép phải
	add_child(mm)
