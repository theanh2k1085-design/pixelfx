extends CharacterBody2D
## Player — sprite chibi 2-đầu (64 px, 4 hướng × idle 2 frame) + normal map cho 2D lighting.
## Sheet sinh bởi tools/gen_characters.py (design/02 §2).

class_name Player

const SPEED := 150.0

@export var is_female := false

var facing := "down"
var _frames := {}
var _sprite: Sprite2D = null
var _anim_t := 0.0
var _frame := 0

func _ready() -> void:
	# Va chạm placeholder — thay bằng CollisionShape thật khi có tilemap va chạm.
	var shape := CollisionShape2D.new()
	var rect := RectangleShape2D.new()
	rect.size = Vector2(20, 24)
	shape.shape = rect
	shape.position = Vector2(0, -12)
	add_child(shape)

	# "Linh quang" bám theo nhân vật — đèn hero, shadow bật ở tier Trung+.
	var light := PointLight2D.new()
	light.texture = Gfx.radial_light(256, Color(1.0, 0.92, 0.72) if not is_female else Color(0.72, 0.95, 1.0))
	light.texture_scale = 2.6
	light.energy = 0.85
	light.position = Vector2(0, -28)
	light.add_to_group("hero_lights")
	add_child(light)

	# Sprite + normal map (texture_normal → PointLight2D tạo mô-đun, design/01 §3.2)
	_frames = CharacterSprites.get(is_female)
	_sprite = Sprite2D.new()
	_sprite.offset = Vector2(0, 30)     # pivot ở chân (frame 64×64)
	_sprite.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	add_child(_sprite)
	_apply_frame()

func _physics_process(_delta: float) -> void:
	var dir := Input.get_vector("move_left", "move_right", "move_up", "move_down")
	velocity = dir * SPEED
	move_and_slide()
	if dir.length_squared() > 0.0:
		if absf(dir.x) > absf(dir.y):
			facing = "left" if dir.x < 0.0 else "right"
		else:
			facing = "up" if dir.y < 0.0 else "down"

func _process(delta: float) -> void:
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
