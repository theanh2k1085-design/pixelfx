extends Node
## Sfx (autoload) — phát âm thanh tổng hợp assets/audio/*.wav (sinh bởi tools/gen_audio.py).
## Pool AudioStreamPlayer + pitch ngẫu nhiên nhẹ; tự nối tín hiệu quest/ngất.

const FILES := ["click", "pickup", "hit", "die", "slash", "levelup", "quest", "faint", "thunder", "craft"]
const POOL := 6

var enabled := true
var volume_scale := 0.8             # 0..1 — SettingsPopup chỉnh
var _players: Array = []
var _streams := {}

func _ready() -> void:
	for i in POOL:
		var p := AudioStreamPlayer.new()
		p.bus = "Master"
		add_child(p)
		_players.append(p)
	for f in FILES:
		var s = load("res://assets/audio/%s.wav" % f)
		if s:
			_streams[f] = s
	# âm báo toàn cục
	GameState.quest_completed.connect(_on_quest)
	GameState.player_fainted.connect(_on_faint)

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
