extends CPUParticles2D
## Motes — đốm linh khí bay quanh nhân vật (design/01 §6). CPU particle cho loại vĩnh viễn.
## set_budget(ratio) do Quality gọi qua group "motes".

var target: Node2D = null
var _base_amount := 60
var _budget := 1.0        # theo Quality tier
var _zoom_factor := 1.0   # zoom out giảm hạt (design/03 §4.4)

func _ready() -> void:
	add_to_group("motes")
	lifetime = 6.0
	preprocess = 6.0
	emission_shape = CPUParticles2D.EMISSION_SHAPE_RECTANGLE
	emission_rect_extents = Vector2(300, 170)
	direction = Vector2(0, -1)
	spread = 30.0
	gravity = Vector2(0, -6)
	initial_velocity_min = 4.0
	initial_velocity_max = 12.0
	scale_amount_min = 1.6
	scale_amount_max = 2.8
	color = Color(1.0, 0.93, 0.72, 0.5)
	amount = _base_amount
	z_index = 5

func _process(_delta: float) -> void:
	if target:
		global_position = target.global_position

func set_budget(ratio: float) -> void:
	_budget = ratio
	_apply_amount()

func set_zoom_factor(f: float) -> void:
	_zoom_factor = clampf(f, 0.35, 1.2)
	_apply_amount()

func _apply_amount() -> void:
	amount = maxi(6, int(float(_base_amount) * _budget * _zoom_factor))
	restart()
