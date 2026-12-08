extends Control
## BreakthroughMinigame — mini-game đột phá/độ kiếp (design/04 §2.2):
##   Giai đoạn 1: GIỮ nút "Tụ linh" tới đầy (thả ra là tụt dần).
##   Giai đoạn 2: né Lôi kiếp — lôi đánh vào 1/3 lane sau khi báo trước, bấm ◀▶ để đổi lane.
## Số đạo lôi lấy từ content/realms.json (breakthrough.thien_kiep.lightning_bolts của cảnh giới kế).

class_name BreakthroughMinigame

signal finished(success: bool)

enum Phase { CHARGE, KIEP, DONE }

const LANE_X := [226.0, 320.0, 414.0]
const ARENA_TOP := 88.0
const ARENA_BOT := 292.0

var character: CharacterData = null

var _phase: int = Phase.CHARGE
var _charge := 0.0
var _hp := 100.0
var _bolts_left := 3
var _lane := 1
var _holding := false
var _bolt_lane := -1            # lane đang báo trước (-1 = không)
var _telegraph_t := 0.0
var _cooldown_t := 0.0
var _flash_t := {}              # lane -> thời gian chớp trắng khi đánh trúng
var _rng := RandomNumberGenerator.new()

var _charge_bar: ProgressBar = null
var _hp_bar: ProgressBar = null
var _info: Label = null
var _hold_btn: Button = null

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP
	_rng.randomize()
	_build_ui()
	var bolts := _next_realm_bolts()
	_info.text = "Giai đoạn 1 — giữ \"Tụ Linh\" tới đầy. Lôi kiếp: %d đạo." % bolts

func _build_ui() -> void:
	var dim := ColorRect.new()
	dim.color = Color(0.03, 0.04, 0.08, 0.82)
	dim.set_anchors_preset(Control.PRESET_FULL_RECT)
	add_child(dim)

	var title := Label.new()
	title.text = "★ ĐỘ KIẾP ★"
	title.set_anchors_preset(Control.PRESET_TOP_LEFT)
	title.position = Vector2(20, 12)
	title.add_theme_font_size_override("font_size", 18)
	add_child(title)

	_hp_bar = _bar(Vector2(20, 44), 180, "Khí huyết")
	_charge_bar = _bar(Vector2(220, 44), 220, "Tu vi")

	_info = Label.new()
	_info.position = Vector2(20, 70)
	_info.add_theme_font_size_override("font_size", 11)
	add_child(_info)

	_hold_btn = Button.new()
	_hold_btn.text = "TỤ LINH\ngiữ tại đây"
	_hold_btn.position = Vector2(230, 306)
	_hold_btn.custom_minimum_size = Vector2(180, 46)
	_hold_btn.button_down.connect(func(): _holding = true)
	_hold_btn.button_up.connect(func(): _holding = false)
	add_child(_hold_btn)

	var left := Button.new()
	left.text = "◀"
	left.position = Vector2(150, 306)
	left.custom_minimum_size = Vector2(64, 46)
	left.pressed.connect(func(): _move_lane(-1))
	add_child(left)
	var right := Button.new()
	right.text = "▶"
	right.position = Vector2(426, 306)
	right.custom_minimum_size = Vector2(64, 46)
	right.pressed.connect(func(): _move_lane(1))
	add_child(right)

	var quit := Button.new()
	quit.text = "Bỏ cuộc"
	quit.position = Vector2(520, 306)
	quit.custom_minimum_size = Vector2(96, 46)
	quit.pressed.connect(func(): _end(false))
	add_child(quit)

func _bar(pos: Vector2, w: float, label: String) -> ProgressBar:
	var l := Label.new()
	l.text = label
	l.position = pos
	l.add_theme_font_size_override("font_size", 11)
	add_child(l)
	var b := ProgressBar.new()
	b.position = pos + Vector2(0, 16)
	b.custom_minimum_size = Vector2(w, 18)
	b.max_value = 100.0
	add_child(b)
	return b

# --- Logic ---

func _next_realm_bolts() -> int:
	var order := []
	for id in ContentDB.realms:
		order.append(ContentDB.realms[id])
	order.sort_custom(func(a, b): return int(a.get("order", 0)) < int(b.get("order", 0)))
	for r in order:
		if int(r.get("order", 0)) > int(ContentDB.realm(character.realm_id).get("order", 0)):
			var n := int(r.get("breakthrough", {}).get("thien_kiep", {}).get("lightning_bolts", 0))
			return clampi(maxi(n, 3), 3, 9)
	return 3

func _process(delta: float) -> void:
	match _phase:
		Phase.CHARGE:
			var holding := _holding or Input.is_key_pressed(KEY_SPACE)
			_charge = clampf(_charge + (0.38 if holding else -0.14) * delta, 0.0, 1.0)
			_charge_bar.value = _charge * 100.0
			if _charge >= 1.0:
				_phase = Phase.KIEP
				_bolts_left = _next_realm_bolts()
				_cooldown_t = 1.2
				_hold_btn.disabled = true
				_hold_btn.text = "HỘ THỂ!"
				_info.text = "Giai đoạn 2 — lôi kiếp giáng thế! Đổi lane bằng ◀▶."
				VfxLibrary.play(self, "magic-circle-cast", Vector2(320, 220))
		Phase.KIEP:
			_kiep_tick(delta)
	for lane in _flash_t:
		_flash_t[lane] = maxf(0.0, _flash_t[lane] - delta * 2.4)
	queue_redraw()

func _kiep_tick(delta: float) -> void:
	if _bolt_lane < 0:
		_cooldown_t -= delta
		if _cooldown_t <= 0.0:
			_bolt_lane = _rng.randi_range(0, 2)     # báo trước lane sắp đánh
			_telegraph_t = 0.95
	else:
		_telegraph_t -= delta
		if _telegraph_t <= 0.0:
			_strike()

func _strike() -> void:
	var lane := _bolt_lane
	_bolt_lane = -1
	Sfx.play("thunder")
	get_tree().call_group("camera", "shake", 4.5, 0.3)
	_flash_t[lane] = 1.0
	VfxLibrary.play(self, "lightning-strike", Vector2(LANE_X[lane], 190))
	if lane == _lane:
		_hp = maxf(0.0, _hp - 25.0)
		_hp_bar.value = _hp
	_bolts_left -= 1
	_info.text = "Khí huyết %.0f — lôi kiếp còn %d đạo." % [_hp, _bolts_left]
	if _hp <= 0.0:
		_end(false)
	elif _bolts_left <= 0:
		_end(true)
	else:
		_cooldown_t = 1.0

func _move_lane(dir: int) -> void:
	_lane = clampi(_lane + dir, 0, 2)

func _end(success: bool) -> void:
	if _phase == Phase.DONE:
		return
	_phase = Phase.DONE
	_hold_btn.disabled = true
	if success:
		_info.text = "ĐỘ KIẾP THÀNH CÔNG! Cảnh giới đột phá."
		VfxLibrary.play(self, "mana-burst", Vector2(320, 200))
	else:
		_info.text = "Đột phá thất bại… tu vi tổn thất nhẹ."
	await get_tree().create_timer(1.6).timeout
	finished.emit(success)
	queue_free()

func _unhandled_key_input(event: InputEvent) -> void:
	var k := event as InputEventKey
	if k == null or not k.pressed:
		return
	if k.keycode == KEY_LEFT:
		_move_lane(-1)
	elif k.keycode == KEY_RIGHT:
		_move_lane(1)

# --- Vẽ arena ---

func _draw() -> void:
	# nền arena
	draw_rect(Rect2(180, ARENA_TOP, 280, ARENA_BOT - ARENA_TOP), Color(0.10, 0.12, 0.20, 0.9))
	for i in 3:
		var x: float = LANE_X[i]
		# lane
		draw_rect(Rect2(x - 44, ARENA_TOP, 88, ARENA_BOT - ARENA_TOP), Color(0.16, 0.19, 0.30))
		draw_line(Vector2(x - 44, ARENA_TOP), Vector2(x - 44, ARENA_BOT), Color(0.25, 0.30, 0.42))
		# báo trước lôi
		if _bolt_lane == i and _telegraph_t > 0.0:
			var blink := 0.35 + 0.35 * absf(sin(_telegraph_t * 18.0))
			draw_rect(Rect2(x - 44, ARENA_TOP, 88, ARENA_BOT - ARENA_TOP), Color(1, 0.25, 0.2, blink))
		# chớp trắng sau khi đánh
		if _flash_t.has(i) and _flash_t[i] > 0.0:
			draw_rect(Rect2(x - 44, ARENA_TOP, 88, ARENA_BOT - ARENA_TOP), Color(1, 1, 1, _flash_t[i] * 0.8))
	# người chơi (marker sáng) ở lane hiện tại
	var px: float = LANE_X[_lane]
	draw_circle(Vector2(px, ARENA_BOT - 26), 14, Color(0.55, 0.85, 1.0, 0.9))
	draw_circle(Vector2(px, ARENA_BOT - 26), 8, Color(0.9, 0.97, 1.0))
