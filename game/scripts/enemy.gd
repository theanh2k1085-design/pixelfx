extends CharacterBody2D
## Enemy — yêu thú trong thế giới mở: đi lang thang, đuổi theo khi thấy player,
## chạm gây sát thương, chết rơi loot theo loot_tables.json (design/04 §1–3).

class_name Enemy

const WANDER_EVERY := 3.5
const RESPAWN_SEC := 75.0          # quái hồi sinh tại chỗ sau ~1 phút rưỡi

var data := {}               # dòng từ content/enemies.json
var hp := 60
var _player: Node2D = null
var _wander_t := 0.0
var _wander_dir := Vector2.ZERO
var _hit_flash := 0.0
var _touch_cd := 0.0
var _home := Vector2.ZERO
var _dead := false
var _respawn_t := 0.0
var _lod_accum := 0.0
var _windup := 0.0                 # báo đòn: 0.35s trước khi cắn (thân ánh cam)

static func spawn(parent: Node, enemy_data: Dictionary, pos: Vector2) -> Enemy:
	var e := Enemy.new()
	e.data = enemy_data
	e.hp = float(enemy_data.get("hp", 50))
	e.position = pos
	e._home = pos
	parent.add_child(e)
	e.add_to_group("enemies")
	return e

func _ready() -> void:
	_player = get_tree().get_first_node_in_group("player")
	var shape := CollisionShape2D.new()
	var rect := RectangleShape2D.new()
	rect.size = Vector2(22, 18)
	shape.shape = rect
	shape.position = Vector2(0, -10)
	add_child(shape)
	collision_layer = 1
	collision_mask = 1

func _physics_process(delta: float) -> void:
	if _dead:
		return
	_touch_cd = maxf(0.0, _touch_cd - delta)
	if _player == null:
		return
	# LOD: quái ở xa (>640px) chỉ suy nghĩ 5 lần/giây — tiết kiệm CPU cho máy yếu
	var far := global_position.distance_to(_player.global_position) > 640.0
	if far:
		_lod_accum += delta
		if _lod_accum < 0.2:
			return
		_lod_accum = 0.0
	var to_player := _player.global_position - global_position
	var aggro := float(data.get("aggro_range", 200))
	if TimeOfDay.is_night():
		aggro *= 1.35                     # đêm: yêu thú hung hăng hơn (design/04 §3)
	var speed := float(data.get("speed", 70))
	if to_player.length() < aggro and float(data.get("touch_damage", 0)) > 0.0:
		velocity = to_player.normalized() * speed           # đuổi
	elif to_player.length() < aggro * 0.6:
		velocity = -to_player.normalized() * speed * 0.8    # thỏ: chạy trốn
	else:
		_wander_t -= delta
		if _wander_t <= 0.0:
			_wander_t = WANDER_EVERY + randf() * 2.0
			_wander_dir = Vector2.RIGHT.rotated(randf() * TAU)
		velocity = _wander_dir * speed * 0.45
	move_and_slide()

	# chạm player gây sát thương — có 0.35s "báo đòn" để người chơi kịp né
	if _windup > 0.0:
		_windup -= delta
		if _windup <= 0.0:
			_touch_cd = 1.2
			var dmg0 := float(data.get("touch_damage", 0))
			if dmg0 > 0.0 and _player != null \
					and global_position.distance_to(_player.global_position) < float(data.get("attack_range", 0)) + 26.0:
				GameState.player_take_damage(dmg0)
	elif _touch_cd <= 0.0 and to_player.length() < float(data.get("attack_range", 0)) + 12.0:
		var dmg := float(data.get("touch_damage", 0))
		if dmg > 0.0:
			_windup = 0.35
			queue_redraw()

func take_damage(n: float, crit := false) -> void:
	if _dead:
		return
	hp -= n
	_hit_flash = 0.18
	if crit:
		FloatText.spawn(get_parent(), global_position + Vector2(0, -34), "%d!" % int(n), Color8(255, 120, 80))
	else:
		FloatText.spawn(get_parent(), global_position + Vector2(0, -34), str(int(n)), Color8(255, 224, 130))
	Sfx.play("hit")
	queue_redraw()
	if hp <= 0.0:
		_die()

func _die() -> void:
	Sfx.play("die", -2.0)
	VfxLibrary.play(get_parent(), "poof", global_position + Vector2(0, -14))
	_roll_loot()
	if GameState.active:
		GameState.active.tu_vi += float(data.get("tu_vi_on_kill", 0))
	GameState.register_kill(str(data.get("id", "")))
	# ẩn đi, hồi sinh tại chỗ sau RESPAWN_SEC (giữ vùng săn luôn có quái)
	_dead = true
	_respawn_t = RESPAWN_SEC
	visible = false
	collision_layer = 0
	collision_mask = 0

func _respawn() -> void:
	hp = float(data.get("hp", 50))
	_dead = false
	visible = true
	collision_layer = 1
	collision_mask = 1
	position = _home

func _roll_loot() -> void:
	var table := ContentDB.loot_table(str(data.get("loot_table", "")))
	if table.is_empty():
		return
	var rolls: Array = table.get("rolls", [1, 1])
	var times := randi_range(int(rolls[0]), int(rolls[1]))
	for i in times:
		var entry := _weighted_pick(table.get("entries", []))
		if entry.is_empty():
			continue
		var count: Array = entry.get("count", [1, 1])
		var p := Pickup.new()
		p.setup(str(entry.get("item", "")), randi_range(int(count[0]), int(count[1])))
		p.position = position + Vector2(randf_range(-20, 20), randf_range(-16, 16))
		get_parent().add_child(p)

func _weighted_pick(entries: Array) -> Dictionary:
	var total := 0
	for e in entries:
		total += int(e.get("weight", 0))
	if total <= 0:
		return {}
	var roll := randi_range(1, total)
	for e in entries:
		roll -= int(e.get("weight", 0))
		if roll <= 0:
			return e
	return {}

func _process(delta: float) -> void:
	if _dead:
		_respawn_t -= delta
		if _respawn_t <= 0.0:
			_respawn()
		return
	_hit_flash = maxf(0.0, _hit_flash - delta)
	# chỉ vẽ lại khi cần: trúng đòn / ở gần (đuôi xà uốn theo thời gian) — quái xa đỡ tốn fill-rate
	if _hit_flash > 0.0 or _player == null \
			or global_position.distance_to(_player.global_position) < 420.0:
		queue_redraw()

func _draw() -> void:
	var body := Color8(int(data.get("body", [82, 42, 62])[0]),
		int(data.get("body", [82, 42, 62])[1]), int(data.get("body", [82, 42, 62])[2]))
	var belly := Color8(int(data.get("belly", [150, 96, 110])[0]),
		int(data.get("belly", [150, 96, 110])[1]), int(data.get("belly", [150, 96, 110])[2]))
	var s := float(data.get("size", 1.0))
	if _hit_flash > 0.0:
		body = body.lerp(Color(1, 1, 1), 0.7)
	elif _windup > 0.0:
		body = body.lerp(Color(1.0, 0.62, 0.2), 0.6)   # báo đòn: ánh cam
	# bóng
	draw_circle(Vector2(0, 0), 11 * s, Color(0, 0, 0, 0.22))
	var eid := str(data.get("id", ""))
	# thân xoắn (xà) · thân tròn (thỏ) · 4 chân (lang)
	if eid == "hac_lang":
		var trot := sin(Time.get_ticks_msec() * 0.01) * 1.5 * s
		draw_circle(Vector2(0, -12 * s + trot), 12 * s, body)             # thân
		draw_rect(Rect2(-9 * s, -8 * s + trot, 4 * s, 10 * s), body)      # chân
		draw_rect(Rect2(5 * s, -8 * s + trot, 4 * s, 10 * s), body)
		draw_circle(Vector2(12 * s, -22 * s + trot), 8 * s, body)         # đầu
		draw_colored_polygon(PackedVector2Array([Vector2(9 * s, -28 * s + trot),
			Vector2(12 * s, -38 * s + trot), Vector2(15 * s, -28 * s + trot)]), body)  # tai
		draw_circle(Vector2(15 * s, -23 * s + trot), 1.8 * s, Color8(255, 120, 90))    # mắt
		draw_circle(Vector2(-12 * s, -16 * s + trot), 5 * s, body)        # đuôi
		draw_circle(Vector2(-18 * s, -21 * s + trot), 3.5 * s, body)
	elif eid == "yeu_xa":
		for i in 5:
			var p := Vector2(sin(float(i) * 1.1 + Time.get_ticks_msec() * 0.002) * 10.0 * s, -6.0 - i * 5.0 * s)
			draw_circle(p, (7.0 - i * 0.7) * s, body)
		draw_circle(Vector2(0, -34 * s), 8 * s, body)                      # đầu
		draw_circle(Vector2(-3 * s, -36 * s), 2.0 * s, Color8(240, 220, 90))  # mắt
		draw_circle(Vector2(3 * s, -36 * s), 2.0 * s, Color8(240, 220, 90))
	else:
		draw_circle(Vector2(0, -12 * s), 11 * s, body)                     # thân
		draw_circle(Vector2(0, -26 * s), 7 * s, body)                      # đầu
		draw_rect(Rect2(-6 * s, -44 * s, 4 * s, 12 * s), body)             # tai
		draw_rect(Rect2(2 * s, -44 * s, 4 * s, 12 * s), body)
		draw_circle(Vector2(0, -10 * s), 6 * s, belly)
	# thanh máu
	if hp < float(data.get("hp", 50)):
		draw_rect(Rect2(-14, -52 * s, 28, 4), Color(0, 0, 0, 0.5))
		draw_rect(Rect2(-14, -52 * s, 28.0 * clampf(hp / float(data.get("hp", 50)), 0.0, 1.0), 4), Color8(220, 80, 70))
