class_name TilesetBuilder
extends RefCounted
## Dựng TileSet runtime từ atlas.png (sinh bởi tools/gen_atlas.py).
## Toạ độ (col,row) PHẢI khớp bảng TILES trong tools/gen_atlas.py.

const TILE := 32
const ATLAS_PATH := "res://assets/tiles/atlas.png"

const TILES := {
	"grass_a": Vector2i(0, 0),
	"grass_b": Vector2i(1, 0),
	"grass_c": Vector2i(2, 0),
	"grass_flowers": Vector2i(3, 0),
	"dirt": Vector2i(4, 0),
	"sand": Vector2i(5, 0),
	"water": Vector2i(6, 0),
	"water_deep": Vector2i(7, 0),
	"stone": Vector2i(0, 1),
	"stone_moss": Vector2i(1, 1),
	"wall": Vector2i(2, 1),
	"roof": Vector2i(3, 1),
	"floor": Vector2i(4, 1),
	"window": Vector2i(5, 1),
	"door": Vector2i(6, 1),
	"trunk": Vector2i(7, 1),
	"leaves_a": Vector2i(0, 2),
	"leaves_b": Vector2i(1, 2),
	"bridge": Vector2i(2, 2),
	"rice": Vector2i(3, 2),
	"lily": Vector2i(4, 2),
	"rock": Vector2i(5, 2),
}

static var _cached: TileSet = null

static func build() -> TileSet:
	if _cached != null:
		return _cached
	var ts := TileSet.new()
	ts.tile_size = Vector2i(TILE, TILE)
	var src := TileSetAtlasSource.new()
	src.texture = load(ATLAS_PATH)
	src.texture_region_size = Vector2i(TILE, TILE)
	for key in TILES:
		src.create_tile(TILES[key])
	ts.add_source(src, 0)
	_cached = ts
	return ts

static func atlas(tile_name: String) -> Vector2i:
	if not TILES.has(tile_name):
		push_warning("[Tileset] Tile không có: %s" % tile_name)
		return TILES["grass_a"]
	return TILES[tile_name]
