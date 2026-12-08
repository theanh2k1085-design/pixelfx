extends CharacterBody2D
## NpcCompanion — bạn đồng hành: bám theo vai chính, tự đổi sprite khi đổi vai (design/02 §1.3).

class_name NpcCompanion

const SPEED := 130.0

@export var is_female := true

var follow_target: Node2D = null
var facing := "down"
var _frames := {}
var _sprite: Sprite2D = null
var _anim_t := 0.0
var _frame := 0

func _ready() -> void:
	add_to_group("companions")          # minimap chấm vàng
	var shape := CollisionShape2D.new()
	var rect := RectangleShape2D.new()
	rect.size = Vector2(20, 24)
	shape.shape = rect
	shape.position = Vector2(0, -12)
	add_child(shape)

	_sprite = Sprite2D.new()
	_sprite.offset = Vector2(0, 30)
	_sprite.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	add_child(_sprite)
	set_character(is_female)

func set_character(female: bool) -> void:
	is_female = female
	facing = "down"
	_frames = CharacterSprites.get(is_female)
	_apply_frame()

func _physics_process(_delta: float) -> void:
	if follow_target == null:
		return
	var to := follow_target.global_position - global_position
	var d := to.length()
	if d > 1600.0:
		global_position = follow_target.global_position + Vector2(48, 0)   # teleport khi quá xa
		return
	if d > 96.0:
		velocity = to.normalized() * SPEED
	elif d > 52.0:
		velocity = to.normalized() * SPEED * 0.55
	else:
		velocity = Vector2.ZERO
	move_and_slide()
	if velocity.length_squared() > 0.0:
		var dir := velocity.normalized()
		if absf(dir.x) > absf(dir.y):
			facing = "left" if dir.x < 0.0 else "right"
		else:
			facing = "up" if dir.y < 0.0 else "down"

func _process(delta: float) -> void:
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
