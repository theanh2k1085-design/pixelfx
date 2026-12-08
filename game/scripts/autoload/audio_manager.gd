extends Node
## Sfx (autoload) — phát âm thanh tổng hợp assets/audio/*.wav (sinh bởi tools/gen_audio.py).
## Pool AudioStreamPlayer + pitch ngẫu nhiên nhẹ; tự nối tín hiệu quest/ngất.

const FILES := ["click", "pickup", "hit", "die", "slash", "levelup", "quest", "faint", "thunder", "craft", "rain_loop", "night_loop", "wind_loop"]
const POOL := 6

var enabled := true
var volume_scale := 0.8             # 0..1 — SettingsPopup chỉnh
var raining := false                # main._apply_weather cập nhật
var _players: Array = []
var _streams := {}
var _ambient: AudioStreamPlayer = null
var _ambient_name := ""
var _amb_t := 0.0

func _ready() -> void:
	for i in POOL:
		var p := AudioStreamPlayer.new()
		p.bus = "Master"
		add_child(p)
		_players.append(p)
	for f in FILES:
		_load_stream(f)
	# loa môi trường riêng (loop)
	_ambient = AudioStreamPlayer.new()
	_ambient.bus = "Master"
	add_child(_ambient)
	# âm báo toàn cục
	GameState.quest_completed.connect(_on_quest)
	GameState.player_fainted.connect(_on_faint)

func _load_stream(f: String) -> void:
	var s = load("res://assets/audio/%s.wav" % f)
	if s == null:
		return
	if s is AudioStreamWAV and f.ends_with("_loop"):
		s.loop_mode = AudioStreamWAV.LOOP_FORWARD
		s.loop_begin = 0
		s.loop_end = s.data.size() / 2      # mono 16-bit: 2 byte/frame
	_streams[f] = s

func _process(delta: float) -> void:
	# chọn loop môi trường theo thời tiết/giờ (mưa > đêm > gió)
	_amb_t -= delta
	if _amb_t > 0.0:
		return
	_amb_t = 4.0
	var want := "wind_loop"
	if raining:
		want = "rain_loop"
	elif TimeOfDay.is_night():
		want = "night_loop"
	if want == _ambient_name:
		return
	_ambient_name = want
	if not _streams.has(want) or volume_scale <= 0.01:
		_ambient.stop()
		return
	_ambient.stream = _streams[want]
	_ambient.volume_db = -10.0 + linear_to_db(maxf(volume_scale, 0.01))
	_ambient.play()

func _on_quest(_q: Dictionary) -> void:
	play("quest")

func _on_faint() -> void:
	play("faint")

func play(sfx_name: String, volume_db: float = 0.0, pitch_var: float = 0.06) -> void:
	if not enabled or not _streams.has(sfx_name) or volume_scale <= 0.01:
		return
	var target: AudioStreamPlayer = null
	for p in _players:
		if not p.playing:
			target = p
			break
	if target == null:
		target = _players[0]           # hết slot thì cướp player đầu
	target.stream = _streams[sfx_name]
	target.volume_db = volume_db + linear_to_db(maxf(volume_scale, 0.01))
	target.pitch_scale = 1.0 + randf_range(-pitch_var, pitch_var)
	target.play()
