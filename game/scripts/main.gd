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
const NpcScript := preload("res://scripts/npc.gd")
const MiniGameScript := preload("res://scripts/breakthrough_minigame.gd")

var player: Player = null
var companion: NpcCompanion = null
var furnace: AlchemyFurnace = null
var merchant: Merchant = null
var _mg_open := false                # chặn mở chồng mini-game
var _alchemy_recipe := {}            # công thức đang nấu
var _shop_open := false
var _autosave_t := 60.0
var _pause_menu: PauseMenu = null

func _unhandled_input(e: InputEvent) -> void:
	# Esc / nút Back Android = menu tạm dừng
	if e.is_action_pressed("ui_cancel") and not _mg_open:
		_toggle_pause_menu()
		get_viewport().set_input_as_handled()

func _toggle_pause_menu() -> void:
	if _pause_menu:
		_pause_menu.queue_free()
		_pause_menu = null
		get_tree().paused = false
		return
	_pause_menu = PauseMenu.new()
	_pause_menu.resume_requested.connect(_toggle_pause_menu)
	_pause_menu.title_requested.connect(func():
		SaveMgr.save_game("auto")
		get_tree().paused = false
		_pause_menu = null
		get_tree().reload_current_scene())
	hud.get_parent().add_child(_pause_menu)
	get_tree().paused = true
var camera: FreeCamera2D = null
var hud: Control = null
var sheet: CharacterSheet = null
var sky_rect: ColorRect = null
var bg_mod: CanvasModulate = null
var world_tint: CanvasModulate = null   # đèn ngày/đêm (không đặt tên 'modulate' — đè property của Node2D)
var hills_far: Node2D = null
var hills_near: Node2D = null
var _world_accum := 0.0
var _dev_hud: DevHud = null
var _weather: WeatherOverlay = null
var _weather_mode := 0        # 0 tắt · 1 mưa · 2 đom đóm · 3 mưa + đom đóm

func _ready() -> void:
	_setup_input()
	VfxLibrary.discover()
	GameState.active_changed.connect(func(c):
		player.set_character(c.gender == "nu")
		if companion:
			companion.set_character(c.gender != "nu"))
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

	# màn hình tiêu đề — đóng băng thế giới tới khi bấm Chơi mới / Tiếp tục
	get_tree().paused = true
	var menu := TitleMenu.new()
	menu.start_pressed.connect(func(): get_tree().paused = false)
	add_child(menu)

func _process(delta: float) -> void:
	# Time-of-day: màu trời + màu modulate thế giới + năng lượng đèn hero (design/01 §5.3)
	if sky_rect:
		sky_rect.color = TimeOfDay.sky_color()
	if world_tint:
		world_tint.color = TimeOfDay.world_modulate()
	if bg_mod:
		bg_mod.color = TimeOfDay.world_modulate()
	get_tree().call_group("hero_lights", "set_energy", TimeOfDay.light_energy() * 0.9)
	# streaming chunk — throttle 4 lần/giây
	_world_accum += delta
	if _world_accum >= 0.25:
		_world_accum = 0.0
		World.update_around(player.global_position)
	# vị trí nhân vật → GameState (save/load đúng chỗ)
	if player and GameState.active:
		GameState.active.position = player.global_position
		# mưa linh khí: tu vi thấm dần khi trời mưa (design/04 §3)
		if _weather_mode == 1 or _weather_mode == 3:
			GameState.active.tu_vi += 0.35 * delta
	# tự động lưu mỗi 60s vào slot "auto"
	_autosave_t -= delta
	if _autosave_t <= 0.0:
		_autosave_t = 60.0
		SaveMgr.save_game("auto")
		hud.toast("💾 Tự động lưu")
	# zoom phản hồi (design/03 §4.4): zoom out → giảm hạt, tăng sương mù tầng xa
	if camera:
		var z := camera.zoom_target()
		var haze := clampf((1.0 - z) / 0.5, 0.0, 1.0)   # 0 ở zoom≥1 · 1 ở zoom 0.5
		if hills_far:
			hills_far.modulate = Color(1, 1, 1).lerp(Color(0.72, 0.78, 0.92), haze * 0.85)
		if hills_near:
			hills_near.modulate = Color(1, 1, 1).lerp(Color(0.78, 0.83, 0.95), haze * 0.45)
		get_tree().call_group("motes", "set_zoom_factor", lerpf(1.0, 0.5, haze))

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
			_open_breakthrough()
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
		KEY_J:
			player.attack()
		KEY_K:
			player.skill()
		KEY_E:
			if furnace and player.global_position.distance_to(furnace.position) < AlchemyFurnace.INTERACT_DIST:
				_open_alchemy()
			else:
				for s in get_tree().get_nodes_in_group("fishing_spots"):
					if player.global_position.distance_to(s.global_position) < 96.0:
						s._try_use()
						break
		KEY_R:
			if merchant and player.global_position.distance_to(merchant.position) < Merchant.INTERACT_DIST:
				_open_shop()

func _apply_weather() -> void:
	if _weather == null:
		_weather = WeatherOverlay.new()
		add_child(_weather)
	_weather.set_weather(_weather_mode == 1 or _weather_mode == 3,
		_weather_mode == 2 or _weather_mode == 3)
	Sfx.raining = _weather_mode == 1 or _weather_mode == 3

func _open_breakthrough() -> void:
	# Mini-game độ kiếp (giữ tụ linh → né lôi) — design/04 §2.2.
	if _mg_open:
		return
	_mg_open = true
	var mg := MiniGameScript.new()
	mg.character = GameState.active
	mg.finished.connect(_finish_breakthrough)
	hud.get_parent().add_child(mg)      # nổi trên HUD (CanvasLayer)

func _open_shop() -> void:
	# Tiệm buôn (design/04 §7): giá lấy từ content/items.json.
	if _shop_open:
		return
	_shop_open = true
	var pop := ShopPopup.new()
	pop.tree_exited.connect(func(): _shop_open = false)
	hud.get_parent().add_child(pop)

func _open_alchemy() -> void:
	# Luyện đan (design/04 §7): chọn công thức đủ nguyên liệu trong content/recipes.json.
	if _mg_open:
		return
	var r := {}
	for rid in ContentDB.recipes:
		var cand: Dictionary = ContentDB.recipes[rid]
		var ok := true
		for it in cand.get("inputs", []):
			if GameState.count_item(str(it.get("id", ""))) < int(it.get("count", 0)):
				ok = false
				break
		if ok:
			r = cand
			break
	if r.is_empty():
		hud.toast("Không đủ nguyên liệu — nhặt thêm Linh Thảo / Linh Thạch quanh làng.")
		return
	for it in r.get("inputs", []):
		GameState.add_item(str(it["id"]), -int(it["count"]))
	_alchemy_recipe = r
	_mg_open = true
	var mg := AlchemyMiniGame.new()
	mg.recipe = r
	mg.finished.connect(_finish_alchemy)
	hud.get_parent().add_child(mg)

func _finish_alchemy(success: bool, quality: int) -> void:
	_mg_open = false
	var r: Dictionary = _alchemy_recipe
	if success:
		var n := 1 + maxi(0, quality - 1)          # trúng 2 → 2 đan, trúng 3 → 3 đan
		for o in r.get("outputs", []):
			GameState.add_item(str(o.get("id", "")), n)
		if GameState.active:
			GameState.active.tu_vi += float(r.get("tu_vi_bonus", 0)) * (1.0 + quality * 0.5)
		hud.toast("Luyện đan thành công ×%d (chất lượng %d/3)" % [n, quality])
		Sfx.play("craft")
		VfxLibrary.play(self, "heal-aoe", furnace.position + Vector2(0, -40))
	else:
		hud.toast("Nổ lò — mất nguyên liệu.")
		Sfx.play("faint", -4.0)
		VfxLibrary.play(self, "poof", furnace.position + Vector2(0, -40))
	GameState.check_quests()

func _finish_breakthrough(success: bool) -> void:
	_mg_open = false
	var c := GameState.active
	if success:
		GameState.flags["thien_kiep_done"] = true
		var r := ContentDB.realm(c.realm_id)
		var tiers := int(r.get("tiers", 1))
		if c.realm_tier < tiers:
			c.realm_tier += 1
		else:
			var order := []
			for id in ContentDB.realms:
				order.append(ContentDB.realms[id])
			order.sort_custom(func(a, b): return int(a.get("order", 0)) < int(b.get("order", 0)))
			for rr in order:
				if int(rr.get("order", 0)) > int(r.get("order", 0)):
					c.realm_id = str(rr.get("id"))
					c.realm_tier = 1
					break
		c.tu_vi = 0.0
		hud.toast("Đột phá thành công: %s!" % c.realm_label())
		Sfx.play("levelup")
		camera.shake(5.0, 0.45)
		VfxLibrary.play_for(self, "mana-burst", player.global_position + Vector2(0, -40))
		VfxLibrary.play(self, "level-up", player.global_position + Vector2(0, -90))
	else:
		c.tu_vi = maxf(0.0, c.tu_vi * 0.9)
		hud.toast("Đột phá thất bại — tu vi tổn thất nhẹ.")
		Sfx.play("faint", -4.0)
	GameState.check_quests()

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
	var sun := preload("res://scripts/sun_moon.gd").new()
	layer.add_child(sun)

func _build_parallax() -> void:
	var bg := ParallaxBackground.new()
	add_child(bg)
	# đèn ngày/đêm riêng cho canvas parallax (đồi + mây — canvas tách với world)
	bg_mod = CanvasModulate.new()
	bg.add_child(bg_mod)
	var l1 := ParallaxLayer.new()
	l1.motion_scale = Vector2(0.25, 0.0)
	bg.add_child(l1)
	hills_far = HillsScript.new()
	hills_far.band_color = Color8(74, 96, 128)
	hills_far.base_y = 170.0
	hills_far.amplitude = 55.0
	l1.add_child(hills_far)
	var l2 := ParallaxLayer.new()
	l2.motion_scale = Vector2(0.5, 0.0)
	bg.add_child(l2)
	hills_near = HillsScript.new()
	hills_near.band_color = Color8(58, 82, 74)
	hills_near.base_y = 240.0
	hills_near.amplitude = 80.0
	l2.add_child(hills_near)
	# mây trôi 2 tầng (design/01 §3.1)
	var lc1 := ParallaxLayer.new()
	lc1.motion_scale = Vector2(0.12, 0.04)
	bg.add_child(lc1)
	var clouds_far := CloudLayer.new()
	clouds_far.speed = 5.0
	clouds_far.cloud_color = Color(1, 1, 1, 0.55)
	lc1.add_child(clouds_far)
	var lc2 := ParallaxLayer.new()
	lc2.motion_scale = Vector2(0.3, 0.08)
	bg.add_child(lc2)
	var clouds_near := CloudLayer.new()
	clouds_near.speed = 11.0
	clouds_near.cloud_color = Color(1, 1, 1, 0.8)
	lc2.add_child(clouds_near)

func _build_player() -> void:
	player = PlayerScript.new()
	player.is_female = false
	player.position = Vector2(512, 512)
	add_child(player)

	companion = NpcScript.new()
	companion.is_female = true
	companion.follow_target = player
	companion.position = player.position + Vector2(48, 24)
	add_child(companion)

	# đan lô trước nhà làng Vân Khê (design/04 §7 — luyện đan)
	furnace = AlchemyFurnace.new()
	furnace.position = Vector2(480, 448)
	furnace.activated.connect(_open_alchemy)
	furnace.add_to_group("map_poi")
	add_child(furnace)

	# thương nhân trong nhà (mua/bán — design/04 §7 buôn bán)
	merchant = Merchant.new()
	merchant.position = Vector2(416, 300)
	merchant.activated.connect(_open_shop)
	merchant.add_to_group("map_poi")
	add_child(merchant)

	# cổng dịch chuyển làng ↔ vùng hoang (đi săn boss cho nhanh)
	var wp_home := Waypoint.new()
	wp_home.position = Vector2(600, 460)
	wp_home.add_to_group("map_poi")
	add_child(wp_home)
	var wp_wild := Waypoint.new()
	wp_wild.position = Vector2(2112, 1712)      # vùng hoang: gần khu boss spawn
	wp_wild.add_to_group("map_poi")
	add_child(wp_wild)
	wp_home.target = wp_wild
	wp_wild.target = wp_home
	wp_home.used.connect(func(_t): hud.toast("Đã tới vùng hoang — cẩn thận!"))
	wp_wild.used.connect(func(_t): hud.toast("Đã về làng Vân Khê"))

	GameState.player_fainted.connect(func():
		player.global_position = Vector2(512, 512)
		camera.recenter()
		camera.shake(7.0, 0.5)
		hud.toast("Khí huyết cạn kiệt — hồi phục tại làng Vân Khê"))
	GameState.player_damaged.connect(func(n):
		FloatText.spawn(self, player.global_position + Vector2(0, -56), "-" + str(int(n)), Color8(255, 110, 100))
		camera.shake(3.5, 0.22))
	Quality.tier_changed.connect(func(msg):
		hud.toast(msg))

	world_tint = CanvasModulate.new()
	world_tint.color = Color(1, 1, 1)
	add_child(world_tint)

func _build_motes() -> void:
	var motes := MotesScript.new()
	add_child(motes)
	motes.target = player

func _build_camera() -> void:
	camera = CameraScript.new()
	camera.add_to_group("camera")        # shake qua call_group từ nơi khác
	camera.follow_target = player
	camera.position = player.position
	add_child(camera)
	camera.make_current()

func _build_ui() -> void:
	sheet = SheetScript.new()
	hud = HudScript.new()
	hud.add_to_group("ui_root")        # popup/minigame từ nơi khác (điểm câu…) treo vào đây
	var ui_layer := CanvasLayer.new()
	ui_layer.layer = 10
	add_child(ui_layer)
	ui_layer.add_child(hud)
	ui_layer.add_child(sheet)
	hud.setup(player, camera, sheet)
	sheet.character = GameState.active
