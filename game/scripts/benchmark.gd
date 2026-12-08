extends Node2D
## Benchmark — scene stress theo design/05 §5: 9 chunk + 8 đèn + 400 hạt + VFX dày.
## Chạy scene này trong editor (Play Scene), đứng yên 10 giây → log gợi ý tier.
## F1/F2/F3 = ép tier Thấp/Trung/Cao ngay để so.

var _dev: DevHud = null
var _t := 0.0
var _samples := 0
var _fps_sum := 0.0
var _done := false
var _bench_seconds := 10.0

func _ready() -> void:
	var env := OS.get_environment("BENCH_SECONDS")
	if env != "":
		_bench_seconds = maxf(1.0, float(env))
	_dev = DevHud.new()
	add_child(_dev)

	var cam := Camera2D.new()
	add_child(cam)
	cam.make_current()

	var chunks := Node2D.new()
	add_child(chunks)
	World.container = chunks
	World.update_around(Vector2.ZERO)

	# 8 đèn hero (stress 2D lighting + normal map)
	for i in 8:
		var l := PointLight2D.new()
		l.texture = Gfx.radial_light(256, Color(1.0, 0.88, 0.66))
		l.texture_scale = 4.0
		l.energy = 1.0
		l.position = Vector2(-420 + i * 120, 40)
		l.add_to_group("hero_lights")
		add_child(l)

	# 400 hạt CPU (stress particle)
	var p := CPUParticles2D.new()
	p.amount = 400
	p.lifetime = 5.0
	p.preprocess = 5.0
	p.emission_shape = CPUParticles2D.EMISSION_SHAPE_RECTANGLE
	p.emission_rect_extents = Vector2(320, 180)
	p.direction = Vector2(0, -1)
	p.spread = 180.0
	p.gravity = Vector2(0, -4)
	p.initial_velocity_min = 6.0
	p.initial_velocity_max = 18.0
	p.scale_amount_min = 1.5
	p.scale_amount_max = 2.5
	p.color = Color(1.0, 0.9, 0.65, 0.5)
	add_child(p)

	# VFX dày: mưa + đom đóm + 2 trận pháp
	VfxLibrary.play(self, "rain", Vector2(0, -120))
	VfxLibrary.play(self, "fireflies", Vector2(0, -120))
	VfxLibrary.play(self, "rune-circle", Vector2(-160, 60))
	VfxLibrary.play(self, "rune-circle", Vector2(160, 60))
	VfxLibrary.play(self, "magic-circle-cast", Vector2(0, 80))

func _process(delta: float) -> void:
	if _done:
		return
	_t += delta
	_samples += 1
	_fps_sum += Engine.get_frames_per_second()
	if _t >= _bench_seconds:
		_done = true
		var avg := _fps_sum / maxf(1.0, float(_samples))
		var suggestion := "Thấp"
		if avg >= 55.0:
			suggestion = "Cao"
		elif avg >= 28.0:
			suggestion = "Trung"
		var msg := "[BENCH] avg %.1f fps · draw %d · RAM %.1f MB → gợi ý tier: %s" % [
			avg,
			int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)),
			Performance.get_monitor(Performance.MEMORY_STATIC) / 1048576.0,
			suggestion,
		]
		print(msg)
		_dev.label.text += "\n" + msg
		if OS.get_environment("BENCH_QUIT") == "1":
			get_tree().quit(0)      # chế độ CI: chạy xong thì thoát

func _unhandled_key_input(event: InputEvent) -> void:
	var k := event as InputEventKey
	if k == null or not k.pressed:
		return
	match k.keycode:
		KEY_F1:
			Quality.tier = Quality.Tier.LOW
			Quality.apply()
		KEY_F2:
			Quality.tier = Quality.Tier.MID
			Quality.apply()
		KEY_F3:
			Quality.tier = Quality.Tier.HIGH
			Quality.apply()
