extends CharacterBody2D
## Player — sprite chibi 2-đầu (64 px, 4 hướng × idle 2 frame) + normal map cho 2D lighting.
## Sheet sinh bởi tools/gen_characters.py (design/02 §2).

class_name Player

const SPEED := 150.0

@export var is_female := false

var facing := "down"
var skill_cd := 0.0                  # hồi chiêu Kiếm Quang (giây)
const SKILL_CD := 6.0
const SKILL_RANGE := 210.0
var _frames := {}
var _sprite: Sprite2D = null
var _light: PointLight2D = null
var _anim_t := 0.0
var _moving := false
var _step_t := 0.0                    # bụi chân mỗi ~0.34s khi chạy
var _frame := 0

func _ready() -> void:
	add_to_group("player")
	# Va chạm placeholder — thay bằng CollisionShape thật khi có tilemap va chạm.
	var shape := CollisionShape2D.new()
	var rect := RectangleShape2D.new()
	rect.size = Vector2(20, 24)
	shape.shape = rect
	shape.position = Vector2(0, -12)
	add_child(shape)

	# "Linh quang" bám theo nhân vật — đèn hero, shadow bật ở tier Trung+.
	_light = PointLight2D.new()
	_light.texture_scale = 2.6
	_light.energy = 0.85
	_light.position = Vector2(0, -28)
	_light.add_to_group("hero_lights")
	add_child(_light)

	# Sprite + normal map (texture_normal → PointLight2D tạo mô-đun, design/01 §3.2)
	_sprite = Sprite2D.new()
	_sprite.offset = Vector2(0, 30)     # pivot ở chân (frame 64×64)
	_sprite.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	add_child(_sprite)
	set_character(is_female)

func set_character(female: bool) -> void:
	# Hoán vai nam/nữ: đổi sheet sprite + màu linh quang (design/02 §1.3).
	is_female = female
	facing = "down"
	_frames = CharacterSprites.pick(is_female)
	if _light:
		_light.texture = Gfx.radial_light(256,
			Color(1.0, 0.92, 0.72) if not is_female else Color(0.72, 0.95, 1.0))
	_apply_frame()

func _physics_process(_delta: float) -> void:
	var dir := Input.get_vector("move_left", "move_right", "move_up", "move_down")
	velocity = dir * SPEED
	_moving = dir.length_squared() > 0.0
	move_and_slide()
	if dir.length_squared() > 0.0:
		if absf(dir.x) > absf(dir.y):
			facing = "left" if dir.x < 0.0 else "right"
		else:
			facing = "up" if dir.y < 0.0 else "down"

func _process(delta: float) -> void:
	skill_cd = maxf(0.0, skill_cd - delta)
	# bụi chân nhỏ khi chạy (poof scale 0.32)
	if _moving:
		_step_t -= delta
		if _step_t <= 0.0:
			_step_t = 0.34
			VfxLibrary.play(get_parent(), "poof", global_position + Vector2(0, -2), false, "", 0.32)
	# idle nhấp nhô 2 frame @2fps
	_anim_t += delta
	if _anim_t >= 0.5:
		_anim_t = 0.0
		_frame = 1 - _frame
		_apply_frame()

func _apply_frame() -> void:
	if _frames.is_empty():
		return
	var f: Dictionary = _frames[facing][_frame]
	_sprite.texture = f.tex
	_sprite.texture_normal = f.norm

# --- Chiến đấu (design/04: vòng lặp ngắn — săn yêu thú) ---

func facing_dir() -> Vector2:
	match facing:
		"left":
			return Vector2.LEFT
		"right":
			return Vector2.RIGHT
		"up":
			return Vector2.UP
	return Vector2.DOWN

func _roll_crit(power: float) -> Array:
	# trả về [số, có_chí_mạng] — crit_rate/crit_dmg từ stats + passive công pháp
	var rate := 0.05
	var dmg := 1.6
	if GameState.active:
		rate += float(GameState.active.stats.get("crit_rate", 0.0))
		dmg += float(GameState.active.stats.get("crit_dmg", 0.0))
	rate += GameState.technique_passive("crit_rate")
	dmg += GameState.technique_passive("crit_dmg")
	if randf() < rate:
		return [power * dmg, true]
	return [power, false]

func attack() -> void:
	var dir := facing_dir()
	Sfx.play("slash")
	get_tree().call_group("camera", "shake", 1.5, 0.1)
	VfxLibrary.play(get_parent(), "sword-slash", global_position + dir * 34.0 + Vector2(0, -18), facing == "left")
	var power := 22.0
	if GameState.active:
		power += float(GameState.active.stats.get("the_phach", 0)) * 0.02
	power *= 1.0 + GameState.technique_passive("sat_thuong")     # passive công pháp
	var roll := _roll_crit(power)
	for e in get_tree().get_nodes_in_group("enemies"):
		var to: Vector2 = e.global_position - global_position
		if to.length() < 80.0 and to.normalized().dot(dir) > 0.2:
			e.take_damage(float(roll[0]), bool(roll[1]))

## Kiếm Quang — kỹ năng diện rộng theo hướng nhìn, hồi chiêu 6s (design/04 §6).
func skill() -> bool:
	if skill_cd > 0.0:
		return false
	# passive công pháp: Lôi Vân Tam Thức rút ngắn hồi chiêu (toc_do_ngu_kiem)
	skill_cd = SKILL_CD * clampf(1.0 - GameState.technique_passive("toc_do_ngu_kiem"), 0.5, 1.0)
	var dir := facing_dir()
	Sfx.play("slash", -2.0, 0.12)
	get_tree().call_group("camera", "shake", 3.0, 0.22)
	VfxLibrary.play(get_parent(), "sword-slash", global_position + dir * 110.0 + Vector2(0, -18), facing == "left")
	VfxLibrary.play(get_parent(), "mana-burst", global_position + dir * 150.0 + Vector2(0, -18))
	var power := 35.0
	if GameState.active:
		power += float(GameState.active.stats.get("linh_luc", 0)) * 0.05
	power *= 1.0 + GameState.technique_passive("sat_thuong") \
		+ GameState.technique_passive("linh_luc_max")             # Thủy Mộc Thanh Y
	var roll := _roll_crit(power)
	for e in get_tree().get_nodes_in_group("enemies"):
		var to: Vector2 = e.global_position - global_position
		if to.length() < SKILL_RANGE and to.normalized().dot(dir) > 0.55:
			e.take_damage(float(roll[0]), bool(roll[1]))
	return true
