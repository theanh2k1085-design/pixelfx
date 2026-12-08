extends CharacterBody2D
## NpcCompanion — bạn đồng hành: bám theo vai chính, tự đổi sprite khi đổi vai (design/02 §1.3).

class_name NpcCompanion

const SPEED := 130.0

const BARKS := [
	"Khí linh ở đây thật dồi dào!",
	"Cẩn thận yêu xà đấy!",
	"Làng Vân Khê yên bình thật.",
	"Đi xa hơn có Yêu Xà Vương — đừng chủ quan!",
	"Nấu đan ở lò trước nhà đi, bổ lắm!",
]

var _bark_label: Label = null
var _bark_t := 10.0
var _bark_show := 0.0
var _atk_t := 1.5                   # hỗ trợ chiến đấu: quét quái gần mỗi ~2s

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

	# bong bóng thoại ngẫu nhiên (design/02 §1.3 — bạn đồng hành có hồn)
	_bark_label = Label.new()
	_bark_label.position = Vector2(-72, -86)
	_bark_label.custom_minimum_size = Vector2(144, 20)
	_bark_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_bark_label.add_theme_font_size_override("font_size", 9)
	_bark_label.add_theme_color_override("font_color", Color8(240, 240, 255))
	_bark_label.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.8))
	_bark_label.add_theme_constant_override("shadow_offset_x", 1)
	_bark_label.add_theme_constant_override("shadow_offset_y", 1)
	_bark_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_bark_label.visible = false
	add_child(_bark_label)
	GameState.player_fainted.connect(func(): _bark("Cẩn thận! Ta đưa ngươi về làng."))

func _bark(text: String) -> void:
	if _bark_label == null:
		return
	_bark_label.text = text
	_bark_label.visible = true
	_bark_show = 2.8

func _process(delta: float) -> void:
	# hỗ trợ chiến đấu (design/02 §1.3): chém quái tới gần, sát thương nhỏ
	_atk_t -= delta
	if _atk_t <= 0.0:
		_atk_t = randf_range(1.8, 2.6)
		for e in get_tree().get_nodes_in_group("enemies"):
			if global_position.distance_to(e.global_position) < 72.0:
				e.take_damage(6.0)
				VfxLibrary.play(get_parent(), "sword-slash", global_position + Vector2(0, -26), facing == "left")
				Sfx.play("slash", -8.0)
				break
	if _bark_show > 0.0:
		_bark_show -= delta
		if _bark_show <= 0.0 and _bark_label:
			_bark_label.visible = false
		return
	_bark_t -= delta
	if _bark_t <= 0.0:
		_bark_t = randf_range(28.0, 55.0)
		_bark(BARKS[randi() % BARKS.size()])

func set_character(female: bool) -> void:
	is_female = female
	facing = "down"
	_frames = CharacterSprites.pick(is_female)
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
