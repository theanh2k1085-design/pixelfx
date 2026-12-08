extends Node2D
## Main — dựng scene demo "Làng Vân Khê" hoàn toàn bằng code (không asset nhị phân).
## Cấu trúc lớp theo design/01-art-lighting.md §3.1:
##   trời (CanvasLayer -1) → parallax đồi → chunk → player/đèn → hạt → camera → HUD.

const PlayerScript := preload("res://scripts/player.gd")
const CameraScript := preload("res://scripts/free_camera_2d.gd")
const HudScript := preload("res://scripts/hud.gd")
const SheetScript := preload("res://scripts/character_sheet.gd")
const HillsScript := preload("res://scripts/hills_layer.gd")
const MotesScript := preload("res://scripts/motes.gd")

var player: Player = null
var camera: FreeCamera2D = null
var hud: Control = null
var sheet: CharacterSheet = null
var sky_rect: ColorRect = null
var modulate: CanvasModulate = null
var _world_accum := 0.0
var _dev_hud: DevHud = null
var _weather: WeatherOverlay = null
var _weather_mode := 0        # 0 tắt · 1 mưa · 2 đom đóm · 3 mưa + đom đóm

func _ready() -> void:
	_setup_input()
	VfxLibrary.discover()
	GameState.active_changed.connect(func(c): player.set_character(c.gender == "nu"))
	_build_sky()
	_build_parallax()
	var chunks := Node2D.new()
	chunks.name = "Chunks"
	add_child(chunks)
	World.container = chunks
	_build_player()
	_build_motes()
	_build_camera()
	_build_ui()
	World.update_around(player.global_position)

func _process(delta: float) -> void:
	# Time-of-day: màu trời + màu modulate thế giới + năng lượng đèn hero (design/01 §5.3)
	if sky_rect:
		sky_rect.color = TimeOfDay.sky_color()
	if modulate:
		modulate.color = TimeOfDay.world_modulate()
	get_tree().call_group("hero_lights", "set_energy", TimeOfDay.light_energy() * 0.9)
	# streaming chunk — throttle 4 lần/giây
	_world_accum += delta
	if _world_accum >= 0.25:
		_world_accum = 0.0
		World.update_around(player.global_position)

func _unhandled_key_input(event: InputEvent) -> void:
	var k := event as InputEventKey
	if k == null or not k.pressed:
		return
	match k.keycode:
		KEY_TAB:
			sheet.toggle()
		KEY_F5:
			SaveMgr.save_game("slot1")
			hud.toast("Đã lưu vào slot 1")
		KEY_F9:
			if SaveMgr.load_game("slot1") == OK:
				player.global_position = GameState.active.position
				hud.toast("Đã tải slot 1")
			else:
				hud.toast("Chưa có save")
		KEY_F1:
			TimeOfDay.set_hour(5.0)
		KEY_F2:
			TimeOfDay.set_hour(8.0)
		KEY_F3:
			TimeOfDay.set_hour(12.0)
		KEY_F4:
			TimeOfDay.set_hour(17.5)
		KEY_F6:
			TimeOfDay.set_hour(21.0)
		KEY_F7:
			_breakthrough_demo()
		KEY_F8:
			if _dev_hud == null:
				_dev_hud = DevHud.new()
				add_child(_dev_hud)
				hud.toast("Dev HUD: BẬT")
			else:
				_dev_hud.queue_free()
				_dev_hud = null
				hud.toast("Dev HUD: TẮT")
		KEY_T:
			_weather_mode = (_weather_mode + 1) % 4
			_apply_weather()
			hud.toast("Thời tiết: " + ["trời quang", "mưa", "đom đóm", "mưa + đom đóm"][_weather_mode])

func _apply_weather() -> void:
	if _weather == null:
		_weather = WeatherOverlay.new()
		add_child(_weather)
	_weather.set_weather(_weather_mode == 1 or _weather_mode == 3,
		_weather_mode == 2 or _weather_mode == 3)

func _breakthrough_demo() -> void:
	# Demo chuỗi đột phá: trận pháp tụ linh → nổ khí (đổi màu theo linh căn) → thăng cấp.
	hud.toast("Đột phá! Trận pháp tụ linh…")
	VfxLibrary.play(self, "magic-circle-cast", player.global_position + Vector2(0, -16))
	await get_tree().create_timer(2.6).timeout
	VfxLibrary.play_for(self, "mana-burst", player.global_position + Vector2(0, -40))
	VfxLibrary.play(self, "level-up", player.global_position + Vector2(0, -90))

# --- Dựng scene ---

func _setup_input() -> void:
	_bind_key("move_left", [KEY_A, KEY_LEFT])
	_bind_key("move_right", [KEY_D, KEY_RIGHT])
	_bind_key("move_up", [KEY_W, KEY_UP])
	_bind_key("move_down", [KEY_S, KEY_DOWN])

func _bind_key(action: String, keys: Array) -> void:
	if not InputMap.has_action(action):
		InputMap.add_action(action)
	for k in keys:
		var ev := InputEventKey.new()
		ev.physical_keycode = k
		InputMap.action_add_event(action, ev)

func _build_sky() -> void:
	var layer := CanvasLayer.new()
	layer.layer = -1
	add_child(layer)
	sky_rect = ColorRect.new()
	sky_rect.size = Vector2(640, 360)
	sky_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(sky_rect)

func _build_parallax() -> void:
	var bg := ParallaxBackground.new()
	add_child(bg)
	var l1 := ParallaxLayer.new()
	l1.motion_scale = Vector2(0.25, 0.0)
	bg.add_child(l1)
	var far := HillsScript.new()
	far.band_color = Color8(74, 96, 128)
	far.base_y = 170.0
	far.amplitude = 55.0
	l1.add_child(far)
	var l2 := ParallaxLayer.new()
	l2.motion_scale = Vector2(0.5, 0.0)
	bg.add_child(l2)
	var near := HillsScript.new()
	near.band_color = Color8(58, 82, 74)
	near.base_y = 240.0
	near.amplitude = 80.0
	l2.add_child(near)

func _build_player() -> void:
	player = PlayerScript.new()
	player.is_female = false
	player.position = Vector2(512, 512)
	add_child(player)
	modulate = CanvasModulate.new()
	modulate.color = Color(1, 1, 1)
	add_child(modulate)

func _build_motes() -> void:
	var motes := MotesScript.new()
	add_child(motes)
	motes.target = player

func _build_camera() -> void:
	camera = CameraScript.new()
	camera.follow_target = player
	camera.position = player.position
	add_child(camera)
	camera.make_current()

func _build_ui() -> void:
	sheet = SheetScript.new()
	hud = HudScript.new()
	var ui_layer := CanvasLayer.new()
	ui_layer.layer = 10
	add_child(ui_layer)
	ui_layer.add_child(hud)
	ui_layer.add_child(sheet)
	hud.setup(player, camera, sheet)
	sheet.character = GameState.active
