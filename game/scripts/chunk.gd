extends Node2D
## WorldChunk — 1 chunk 32×32 tile (1024 px): nền bằng TileMapLayer (atlas thật),
## props (cây/đá/sóng) vẽ procedural tất định theo toạ độ. Xem design/03 §2.

class_name WorldChunk

const CHUNK_TILES := 32
const TILE := 32
const CHUNK_PX := TILE * CHUNK_TILES

var coord := Vector2i.ZERO

func _ready() -> void:
	var ground := TileMapLayer.new()
	ground.name = "Ground"
	ground.tile_set = TilesetBuilder.build()
	add_child(ground)
	_fill_ground(ground)

	var props := Props.new()
	props.coord = coord
	add_child(props)

	# Đèn "diễn viên" cho nhà chính ở chunk (0,0) (design/01 §3.2).
	if coord == Vector2i.ZERO:
		var light := PointLight2D.new()
		light.texture = Gfx.radial_light(256, Color(1.0, 0.85, 0.6))
		light.texture_scale = 3.2
		light.energy = 1.0
		light.position = Vector2(280, 420)
		light.add_to_group("lights")
		add_child(light)

# --- Nền: TileMapLayer ---

func _fill_ground(ground: TileMapLayer) -> void:
	var origin := Vector2(coord) * float(CHUNK_PX)
	for ty in CHUNK_TILES:
		for tx in CHUNK_TILES:
			var p := origin + Vector2(tx, ty) * TILE
			ground.set_cell(Vector2i(tx, ty), 0, TilesetBuilder.atlas(_tile_name(p, tx, ty)))
	if coord == Vector2i.ZERO:
		_build_house(ground)

func _tile_name(world_p: Vector2, tx: int, ty: int) -> String:
	var ry := _river_y(world_p.x)
	var d := absf(world_p.y - ry)
	if d < 58.0:
		return "water_deep" if d < 24.0 else "water"
	if d < 78.0:
		# bờ: lát đá/lá sen thỉnh thoảng
		if (tx + ty) % 7 == 0:
			return "lily" if _river_y(world_p.x) > world_p.y else "sand"
		return "sand"
	# đường đất quanh nhà (chunk 0,0)
	if coord == Vector2i.ZERO and _near_house(Vector2(tx, ty) * TILE):
		return "dirt"
	match (tx * 7 + ty * 13 + coord.x * 5 + coord.y * 3) % 11:
		0:
			return "grass_flowers"
		1, 2:
			return "grass_b"
		3:
			return "grass_c"
	return "grass_a"

func _build_house(ground: TileMapLayer) -> void:
	# nhà sàn 6×4 tile quanh (7..12, 11..14)
	for x in range(7, 13):
		ground.set_cell(Vector2i(x, 13), 0, TilesetBuilder.atlas("floor"))
		ground.set_cell(Vector2i(x, 14), 0, TilesetBuilder.atlas("floor"))
		ground.set_cell(Vector2i(x, 11), 0, TilesetBuilder.atlas("wall"))
		ground.set_cell(Vector2i(x, 10), 0, TilesetBuilder.atlas("roof"))
	ground.set_cell(Vector2i(8, 11), 0, TilesetBuilder.atlas("window"))
	ground.set_cell(Vector2i(11, 11), 0, TilesetBuilder.atlas("window"))
	ground.set_cell(Vector2i(9, 14), 0, TilesetBuilder.atlas("door"))
	ground.set_cell(Vector2i(10, 14), 0, TilesetBuilder.atlas("door"))
	# bắc cầu qua sông nếu sông cắt gần nhà
	for x in range(5, 7):
		for y in range(12, 15):
			if _is_water(Vector2(x, y) * TILE):
				ground.set_cell(Vector2i(x, y), 0, TilesetBuilder.atlas("bridge"))

static func _river_y(x: float) -> float:
	return 512.0 + sin(x * 0.004) * 260.0 + sin(x * 0.0013) * 160.0

static func _is_water(world_p: Vector2) -> bool:
	return absf(world_p.y - _river_y(world_p.x)) < 58.0

func _near_house(t: Vector2) -> bool:
	return t.x > 180 and t.x < 440 and t.y > 280 and t.y < 500

# --- Props: cây, đá, sóng nước (vẽ trên nền) ---

class Props extends Node2D:
	var coord := Vector2i.ZERO

	func _draw() -> void:
		var rng := RandomNumberGenerator.new()
		rng.seed = hash(coord) & 0x7FFFFFFF
		var origin := Vector2(coord) * float(CHUNK_PX)

		# sóng lấp lánh trên sông
		for i in 18:
			var t := Vector2(rng.randf_range(0, CHUNK_PX), rng.randf_range(0, CHUNK_PX))
			if WorldChunk._is_water(origin + t):
				draw_rect(Rect2(t, Vector2(10, 3)), Color8(70, 122, 150))

		# cây: thân + tán tròn (12 cây/chunk)
		for i in 12:
			var t := Vector2(rng.randf_range(16, CHUNK_PX - 32), rng.randf_range(16, CHUNK_PX - 40))
			if WorldChunk._is_water(origin + t) or _near_house(t):
				continue
			var s := rng.randf_range(0.8, 1.3)
			draw_rect(Rect2(t + Vector2(6 * s, 18 * s), Vector2(6 * s, 14 * s)), Color8(90, 61, 36))
			var leaf := Color8(30, 58, 34) if rng.randf() < 0.5 else Color8(39, 73, 42)
			draw_circle(t + Vector2(9 * s, 12 * s), 13 * s, leaf)

		# đá
		for i in 4:
			var t := Vector2(rng.randf_range(16, CHUNK_PX - 32), rng.randf_range(16, CHUNK_PX - 32))
			if WorldChunk._is_water(origin + t):
				continue
			draw_circle(t, rng.randf_range(5, 9), Color8(91, 95, 87))

	func _near_house(t: Vector2) -> bool:
		return coord == Vector2i.ZERO and t.x > 180 and t.x < 440 and t.y > 280 and t.y < 500
