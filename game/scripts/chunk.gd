extends Node2D
## WorldChunk — 1 chunk 32×32 tile (1024 px), vẽ placeholder bằng code, tất định theo toạ độ.
## Khi có art thật: thay _draw() bằng TileMapLayer scene đóng gói per-chunk (design/03 §2).

class_name WorldChunk

const TILE := 32
const TILES := 32
const CHUNK_PX := TILE * TILES

var coord := Vector2i.ZERO

const GRASS_A := Color8(47, 74, 44)
const GRASS_B := Color8(54, 84, 48)
const GRASS_C := Color8(43, 68, 39)
const WATER := Color8(46, 93, 122)
const WATER_HI := Color8(70, 122, 150)
const SAND := Color8(138, 122, 79)

func _ready() -> void:
	# Đèn "diễn viên" cho nhà chính ở chunk (0,0) — soft light, không shadow (design/01 §3.2).
	if coord == Vector2i.ZERO:
		var light := PointLight2D.new()
		light.texture = Gfx.radial_light(256, Color(1.0, 0.85, 0.6))
		light.texture_scale = 3.2
		light.energy = 1.0
		light.position = Vector2(280, 420)
		light.add_to_group("lights")
		add_child(light)

func _draw() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(coord) & 0x7FFFFFFF
	var origin := Vector2(coord) * float(CHUNK_PX)

	for ty in TILES:
		for tx in TILES:
			var p := origin + Vector2(tx, ty) * TILE
			draw_rect(Rect2(Vector2(tx, ty) * TILE, Vector2(TILE, TILE)), _cell_color(p, tx, ty))

	# sóng lấp lánh trên sông (vài ô sáng)
	for i in 24:
		var t := Vector2(rng.randf_range(0, CHUNK_PX), rng.randf_range(0, CHUNK_PX))
		if _is_water(origin + t):
			draw_rect(Rect2(t, Vector2(10, 3)), WATER_HI)

	# cây (thân + tán tròn) — 14 cây/chunk
	for i in 14:
		var t := Vector2(rng.randf_range(16, CHUNK_PX - 32), rng.randf_range(16, CHUNK_PX - 40))
		if _is_water(origin + t) or _near_house(t):
			continue
		var s := rng.randf_range(0.8, 1.3)
		draw_rect(Rect2(t + Vector2(6 * s, 18 * s), Vector2(6 * s, 14 * s)), Color8(90, 61, 36))
		var leaf := Color8(30, 58, 34) if rng.randf() < 0.5 else Color8(39, 73, 42)
		draw_circle(t + Vector2(9 * s, 12 * s), 13 * s, leaf)

	# đá
	for i in 5:
		var t := Vector2(rng.randf_range(16, CHUNK_PX - 32), rng.randf_range(16, CHUNK_PX - 32))
		if _is_water(origin + t):
			continue
		draw_circle(t, rng.randf_range(5, 9), Color8(91, 95, 87))

	if coord == Vector2i.ZERO:
		_draw_house_and_path()

func _river_y(x: float) -> float:
	return 512.0 + sin(x * 0.004) * 260.0 + sin(x * 0.0013) * 160.0

func _is_water(world_p: Vector2) -> bool:
	return absf(world_p.y - _river_y(world_p.x)) < 70.0

func _cell_color(world_p: Vector2, tx: int, ty: int) -> Color:
	var ry := _river_y(world_p.x)
	var d := absf(world_p.y - ry)
	if d < 70.0:
		return WATER
	if d < 92.0:
		return SAND
	match (tx * 7 + ty * 13 + coord.x * 5 + coord.y * 3) % 3:
		0: return GRASS_A
		1: return GRASS_B
	return GRASS_C

func _near_house(t: Vector2) -> bool:
	return coord == Vector2i.ZERO and t.x > 180 and t.x < 380 and t.y > 330 and t.y < 500

func _draw_house_and_path() -> void:
	# đường đất chữ S tới nhà
	var path := PackedVector2Array([
		Vector2(0, 560), Vector2(120, 545), Vector2(230, 505), Vector2(280, 470),
		Vector2(300, 475), Vector2(245, 520), Vector2(130, 562), Vector2(0, 578),
	])
	draw_colored_polygon(path, Color8(122, 102, 66))
	# nhà sàn
	var base := Vector2(220, 380)
	draw_rect(Rect2(base + Vector2(6, 24), Vector2(108, 66)), Color8(120, 88, 58))     # thân
	draw_rect(Rect2(base + Vector2(0, 86), Vector2(120, 8)), Color8(90, 66, 44))       # sàn
	var roof := PackedVector2Array([
		base + Vector2(-14, 30), base + Vector2(60, -18), base + Vector2(134, 30),
	])
	draw_colored_polygon(roof, Color8(150, 62, 48))                                    # mái
	draw_rect(Rect2(base + Vector2(18, 44), Vector2(22, 24)), Color8(255, 214, 140))   # cửa sổ ấm
	draw_rect(Rect2(base + Vector2(74, 48), Vector2(28, 42)), Color8(88, 62, 40))      # cửa
	# đèn lồng
	draw_rect(Rect2(base + Vector2(-18, 40), Vector2(10, 14)), Color8(220, 90, 60))
