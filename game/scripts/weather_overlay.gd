class_name WeatherOverlay
extends CanvasLayer
## WeatherOverlay — mưa/đom đóm phủ MÀN HÌNH (không theo camera) — design/01 §6.
## Sheet thời tiết 320×180, scale ×2 phủ kín viewport ảo 640×360.

var _players := {}      # "rain" | "fireflies" -> VfxPlayer

func _ready() -> void:
	layer = 8       # dưới HUD (10), trên thế giới

func set_weather(rain: bool, fireflies: bool) -> void:
	_set_one("rain", rain)
	_set_one("fireflies", fireflies)

func _set_one(vfx_name: String, on: bool) -> void:
	if on and not _players.has(vfx_name):
		var sheet := VfxLibrary.get_sheet(vfx_name)
		if sheet == null:
			return
		# neo pivot×scale tại (pivot×scale) → khung phủ đúng (0,0)..(640,360)
		var p := VfxPlayer.spawn(self, sheet, sheet.pivot * 2.0, false,
			bool(VfxLibrary.ADDITIVE.get(vfx_name, true)), 2.0)
		if vfx_name == "rain":
			p.add_to_group("weather_heavy")     # tier Thấp tắt mưa (Quality.apply)
		_players[vfx_name] = p
	elif not on and _players.has(vfx_name):
		_players[vfx_name].queue_free()
		_players.erase(vfx_name)
