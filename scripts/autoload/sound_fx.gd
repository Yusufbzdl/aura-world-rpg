extends Node
## Prosedürel Ses Efektleri (AudioStreamGenerator — dış ses dosyası gerektirmez).

const SAMPLE_RATE: float = 22050.0


func play_tone(freq_start: float, freq_end: float, duration: float, volume_db: float = -12.0) -> void:
	var player := AudioStreamPlayer.new()
	var gen := AudioStreamGenerator.new()
	gen.mix_rate = SAMPLE_RATE
	gen.buffer_length = duration + 0.05
	player.stream = gen
	player.volume_db = volume_db
	add_child(player)
	player.play()

	var pb := player.get_stream_playback() as AudioStreamGeneratorPlayback
	if pb:
		var frames := int(SAMPLE_RATE * duration)
		var phase := 0.0
		for i in frames:
			var t := float(i) / float(frames)
			var freq := lerpf(freq_start, freq_end, t)
			var env := (1.0 - t) * (1.0 - t)
			var sample := sin(phase * TAU) * env * 0.45
			phase += freq / SAMPLE_RATE
			pb.push_frame(Vector2(sample, sample))

	var timer := get_tree().create_timer(duration + 0.1)
	timer.timeout.connect(func():
		if is_instance_valid(player):
			player.queue_free()
	)


func play_skill() -> void:
	play_tone(520.0, 220.0, 0.18, -14.0)


func play_combo() -> void:
	play_tone(180.0, 65.0, 0.32, -10.0)


func play_pickup() -> void:
	play_tone(660.0, 1180.0, 0.16, -13.0)


func play_level_up() -> void:
	play_tone(523.0, 784.0, 0.28, -10.0)
