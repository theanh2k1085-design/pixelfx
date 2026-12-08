extends Node
## World (autoload) — ChunkManager: nạp/gỡ chunk quanh player, ưu tiên gần camera (design/03 §2).

const ChunkScript := preload("res://scripts/chunk.gd")

const CHUNK_TILES := 32
const TILE := 32
const CHUNK_PX := CHUNK_TILES * TILE        # 1024 px

var container: Node2D = null                 # main.gd gán lúc khởi động
@export var radius_load := 1                 # chunk mỗi phía (3×3 = 9 chunk)
@export var radius_unload := 2

var _loaded := {}                            # Vector2i -> WorldChunk

func update_around(world_pos: Vector2) -> void:
	if container == null:
		return
	var c := _chunk_of(world_pos)
	for y in range(-radius_load, radius_load + 1):
		for x in range(-radius_load, radius_load + 1):
			var key := c + Vector2i(x, y)
			if not _loaded.has(key):
				_spawn_chunk(key)
	for key in _loaded.keys():
		if Vector2(key - c).length() > float(radius_unload) + 0.1:
			_loaded[key].queue_free()
			_loaded.erase(key)

func chunk_count() -> int:
	return _loaded.size()

func _chunk_of(world_pos: Vector2) -> Vector2i:
	return Vector2i(floori(world_pos.x / CHUNK_PX), floori(world_pos.y / CHUNK_PX))

func _spawn_chunk(key: Vector2i) -> void:
	var ch := ChunkScript.new()
	ch.coord = key
	ch.position = Vector2(key) * float(CHUNK_PX)
	container.add_child(ch)
	_loaded[key] = ch
