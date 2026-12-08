class_name VfxPlayer
extends Node2D
## VfxPlayer — phát một VfxSheet tại vị trí trong thế giới.
## One-shot tự hủy khi xong; loop chạy tới khi gọi stop(). Blend additive cho loại "khí".

var sheet: VfxSheet = null
var flip_h := false
var scale_factor := 1.0

var _idx := 0
var _t_ms := 0.0
var _finished := false

static func spawn(parent: Node, s: VfxSheet, pos: Vector2, flip := false, additive := true, scale_factor := 1.0) -> VfxPlayer:
	var p := VfxPlayer.new()
	p.sheet = s
	p.flip_h = flip
	p.scale_factor = scale_factor
	p.z_index = 6
	if additive:
		var mat := CanvasItemMaterial.new()
		mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
		p.material = mat
	parent.add_child(p)
	p.global_position = pos
	return p

func _process(delta: float) -> void:
	if _finished or sheet == null or sheet.frames.is_empty():
		return
	_t_ms += delta * 1000.0
	while _t_ms >= sheet.frames[_idx].duration_ms:
		_t_ms -= sheet.frames[_idx].duration_ms
		_idx += 1
		if _idx >= sheet.frames.size():
			if sheet.loop:
				_idx = 0
			else:
				_finished = true
				queue_free()
				return
	queue_redraw()

func _draw() -> void:
	if sheet == null or sheet.frames.is_empty() or sheet.texture == null:
		return
	var f: Dictionary = sheet.frames[_idx]
	var rect: Rect2 = f.rect
	var dest := Rect2(-sheet.pivot * scale_factor, rect.size * scale_factor)
	if flip_h:
		draw_set_transform(Vector2.ZERO, 0.0, Vector2(-1, 1))
	draw_texture_rect_region(sheet.texture, dest, rect)

func is_finished() -> bool:
	return _finished
