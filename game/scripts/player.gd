extends CharacterBody2D
## Player — di chuyển 4 hướng + sprite chibi placeholder vẽ bằng code.
## Tỷ lệ chuẩn: toàn thân ≈ 2× chiều cao đầu, cao 64 px (design/01 §1, design/02 §2).

class_name Player

const SPEED := 150.0

@export var is_female := false
var facing := Vector2.DOWN

func _ready() -> void:
	# Va chạm placeholder — thay bằng CollisionShape thật khi có tilemap.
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

func _physics_process(_delta: float) -> void:
	var dir := Input.get_vector("move_left", "move_right", "move_up", "move_down")
	velocity = dir * SPEED
	move_and_slide()
	if dir.length_squared() > 0.0:
		facing = dir
		queue_redraw()

func _draw() -> void:
	# Chibi 2 đầu (64 px): đầu 28 px, thân 36 px — placeholder màu, thay bằng sprite thật.
	var body := Color8(58, 86, 140) if not is_female else Color8(62, 132, 110)
	var body_dark := Color8(40, 62, 104) if not is_female else Color8(42, 96, 82)
	var skin := Color8(238, 205, 170)
	var hair := Color8(38, 34, 44) if not is_female else Color8(70, 40, 56)

	# bóng
	draw_circle(Vector2(0, -2), 13, Color(0, 0, 0, 0.25))
	# chân
	draw_rect(Rect2(-9, -18, 7, 18), body_dark)
	draw_rect(Rect2(2, -18, 7, 18), body_dark)
	# thân
	draw_rect(Rect2(-11, -40, 22, 24), body)
	# thắt lưng (bội kiếm / hồ lô)
	draw_rect(Rect2(-11, -26, 22, 4), Color8(210, 180, 110) if not is_female else Color8(230, 190, 210))
	# tay
	draw_rect(Rect2(-15, -38, 5, 16), body)
	draw_rect(Rect2(10, -38, 5, 16), body)
	# đầu (28 px ≈ ½ toàn thân)
	draw_rect(Rect2(-12, -66, 24, 26), skin)
	# tóc
	draw_rect(Rect2(-13, -68, 26, 10), hair)
	draw_rect(Rect2(-13, -62, 4, 12), hair)
	draw_rect(Rect2(9, -62, 4, 12), hair)
	if is_female:
		draw_rect(Rect2(-13, -58, 26, 4), hair)     # dải tóc ngang
	# mắt (2 px), nhìn theo hướng
	var eye_y := -54
	var ex := 0.0
	if absf(facing.x) > 0.1:
		ex = signf(facing.x) * 3.0
	draw_rect(Rect2(-5 + ex, eye_y, 3, 3), Color8(30, 30, 40))
	draw_rect(Rect2(3 + ex, eye_y, 3, 3), Color8(30, 30, 40))
	# phụ kiện bản mệnh: kiếm sau lưng (nam) / hồ lô đan (nữ)
	if not is_female:
		draw_rect(Rect2(12, -52, 3, 30), Color8(190, 200, 220))
		draw_rect(Rect2(11, -24, 5, 5), Color8(150, 110, 60))
	else:
		draw_circle(Vector2(-14, -26), 5, Color8(150, 90, 60))
		draw_rect(Rect2(-15, -33, 3, 6), Color8(120, 70, 45))
