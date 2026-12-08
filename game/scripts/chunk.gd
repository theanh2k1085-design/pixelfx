extends Node2D
## WorldChunk — 1 chunk 32×32 tile (1024 px): nền TileMapLayer (atlas thật),
## va chạm run-length (nước + tường/nhà), props vẽ procedural. Xem design/03 §2.

class_name WorldChunk

const CHUNK_TILES := 32
const TILE := 32
const CHUNK_PX := TILE * CHUNK_TILES

# Ô chặn đường đi: nước + kết cấu nhà (cửa/sàn đi được)
const BLOCKED := ["water", "water_deep", "wall", "roof", "window"]

var coord := Vector2i.ZERO

func _ready() -> void:
	var cells := _build_cells()          # ma trận tên ô 32×32 (gồm cả nhà)

	var ground := TileMapLayer.new()
	ground.name = "Ground"
	ground.tile_set = TilesetBuilder.build()
	add_child(ground)
	for ty in CHUNK_TILES:
		for tx in CHUNK_TILES:
			ground.set_cell(Vector2i(tx, ty), 0, TilesetBuilder.atlas(cells[ty][tx]))

	_build_collision(cells)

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

	_spawn_pickups(cells)
	_spawn_enemies(cells)
	_spawn_fishing(cells)

func _spawn_fishing(cells: Array) -> void:
	# điểm câu trên ô cát sát sông — tối đa 2/chunk, tất định theo toạ độ
	var spots := 0
	var rng := RandomNumberGenerator.new()
	rng.seed = (hash(coord) * 29 + 11) & 0x7FFFFFFF
	for ty in range(1, CHUNK_TILES - 1):
		for tx in range(1, CHUNK_TILES - 1):
			if spots >= 2:
				return
			if cells[ty][tx] != "sand":
				continue
			var near_water := false
			for off in [Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1)]:
				var n: String = cells[ty + off.y][tx + off.x]
				if n == "water" or n == "water_deep":
					near_water = true
					break
			if near_water and rng.randf() < 0.3:
				var s := FishingSpot.new()
				s.position = Vector2(tx * TILE + TILE * 0.5, ty * TILE + TILE * 0.5)
				add_child(s)
				spots += 1

func _spawn_enemies(cells: Array) -> void:
	# 2 yêu thú/chunk (design/04 §3) — tất định theo toạ độ, tránh nước & khu nhà
	var ids := ["yeu_xa", "linh_tho", "hac_lang"]
	var rng := RandomNumberGenerator.new()
	rng.seed = (hash(coord) * 17 + 3) & 0x7FFFFFFF
	# Yêu Xà Vương: chỉ ở vùng hoang (cách làng > 1400px), 15% số chunk
	var center := Vector2(coord * CHUNK_TILES * TILE) + Vector2.ONE * (CHUNK_TILES * TILE * 0.5)
	if center.distance_to(Vector2(512, 512)) > 1400.0 and rng.randf() < 0.15:
		var boss := ContentDB.enemy("xa_vuong")
		if not boss.is_empty():
			var bx := rng.randi_range(3, CHUNK_TILES - 4)
			var by := rng.randi_range(3, CHUNK_TILES - 4)
			if not BLOCKED.has(cells[by][bx]):
				Enemy.spawn(self, boss, Vector2(bx * TILE + TILE * 0.5, by * TILE + TILE * 0.5))
	for i in 2:
		var tx := rng.randi_range(2, CHUNK_TILES - 3)
		var ty := rng.randi_range(2, CHUNK_TILES - 3)
		if BLOCKED.has(cells[ty][tx]) or _near_house(Vector2(tx, ty) * TILE):
			continue
		var data: Dictionary = ContentDB.enemy(ids[rng.randi_range(0, ids.size() - 1)])
		if data.is_empty():
			continue
		Enemy.spawn(self, data, Vector2(tx * TILE + TILE * 0.5, ty * TILE + TILE * 0.5))

func _spawn_pickups(cells: Array) -> void:
	# 4 vật phẩm/chunk, tất định theo toạ độ — linh thạch & linh thảo (design/04 §1)
	var rng := RandomNumberGenerator.new()
	rng.seed = (hash(coord) * 31 + 7) & 0x7FFFFFFF
	for i in 4:
		var tx := rng.randi_range(1, CHUNK_TILES - 2)
		var ty := rng.randi_range(1, CHUNK_TILES - 2)
		if BLOCKED.has(cells[ty][tx]):
			continue
		var p := Pickup.new()
		p.setup("linh_thach_ha" if rng.randf() < 0.55 else "thao_linh_chi", 1)
		p.position = Vector2(tx * TILE + TILE * 0.5, ty * TILE + TILE * 0.5)
		add_child(p)

# --- Ma trận ô: địa hình + nhà ---

func _build_cells() -> Array:
	var origin := Vector2(coord) * float(CHUNK_PX)
	var cells := []
	for ty in CHUNK_TILES:
		var row := []
		for tx in CHUNK_TILES:
			var p := origin + Vector2(tx, ty) * TILE
			row.append(_tile_name(p, tx, ty))
		cells.append(row)
	if coord == Vector2i.ZERO:
		_paint_house(cells)
	return cells

func _tile_name(world_p: Vector2, tx: int, ty: int) -> String:
	var ry := _river_y(world_p.x)
	var d := absf(world_p.y - ry)
	if d < 58.0:
		return "water_deep" if d < 24.0 else "water"
	if d < 78.0:
		if (tx + ty) % 7 == 0:
			return "lily" if _river_y(world_p.x) > world_p.y else "sand"
		return "sand"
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

func _paint_house(cells: Array) -> void:
	for x in range(7, 13):
		cells[13][x] = "floor"
		cells[14][x] = "floor"
		cells[11][x] = "wall"
		cells[10][x] = "roof"
	cells[11][8] = "window"
	cells[11][11] = "window"
	cells[14][9] = "door"
	cells[14][10] = "door"
	for x in range(5, 7):      # bắc cầu qua sông gần nhà
		for y in range(12, 15):
			if _is_water(Vector2(x, y) * TILE):
				cells[y][x] = "bridge"

# --- Va chạm: gộp run ngang thành hình chữ nhật (nhẹ hơn 1 shape/ô) ---

func _build_collision(cells: Array) -> void:
	var body := StaticBody2D.new()
	body.name = "Collision"
	body.collision_layer = 1
	body.collision_mask = 0
	add_child(body)
	for ty in CHUNK_TILES:
		var run_start := -1
		for tx in range(CHUNK_TILES + 1):
			var blocked := tx < CHUNK_TILES and BLOCKED.has(cells[ty][tx])
			if blocked and run_start < 0:
				run_start = tx
			elif not blocked and run_start >= 0:
				var shape := CollisionShape2D.new()
				var rect := RectangleShape2D.new()
				var w := (tx - run_start) * TILE
				rect.size = Vector2(w, TILE)
				shape.shape = rect
				shape.position = Vector2(run_start * TILE + w * 0.5, ty * TILE + TILE * 0.5)
				body.add_child(shape)
				run_start = -1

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

		for i in 18:      # sóng lấp lánh trên sông
			var t := Vector2(rng.randf_range(0, CHUNK_PX), rng.randf_range(0, CHUNK_PX))
			if WorldChunk._is_water(origin + t):
				draw_rect(Rect2(t, Vector2(10, 3)), Color8(70, 122, 150))

		for i in 12:      # cây: thân + tán tròn
			var t := Vector2(rng.randf_range(16, CHUNK_PX - 32), rng.randf_range(16, CHUNK_PX - 40))
			if WorldChunk._is_water(origin + t) or _near_house(t):
				continue
			var s := rng.randf_range(0.8, 1.3)
			draw_rect(Rect2(t + Vector2(6 * s, 18 * s), Vector2(6 * s, 14 * s)), Color8(90, 61, 36))
			var leaf := Color8(30, 58, 34) if rng.randf() < 0.5 else Color8(39, 73, 42)
			draw_circle(t + Vector2(9 * s, 12 * s), 13 * s, leaf)

		for i in 4:       # đá
			var t := Vector2(rng.randf_range(16, CHUNK_PX - 32), rng.randf_range(16, CHUNK_PX - 32))
			if WorldChunk._is_water(origin + t):
				continue
			draw_circle(t, rng.randf_range(5, 9), Color8(91, 95, 87))

	func _near_house(t: Vector2) -> bool:
		return coord == Vector2i.ZERO and t.x > 180 and t.x < 440 and t.y > 280 and t.y < 500
