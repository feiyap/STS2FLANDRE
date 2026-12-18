extends Control

# 芙兰朵露选人背景控制脚本：
# - 默认播放 101_Idle 并定期眨眼（401_Idle）
# - 点击芙兰立绘时播放表情/口型动画与语音（若已放入音频目录）
# - 每次点击屏幕上出现递进裂纹；点击满 4 次后裂纹碎裂并切换为破坏神（Destroyer）立绘

const NORMAL_STANDING_PATH := "res://Flandre/images/characters/spine/flandre_standing.tres"
const DESTROYER_STANDING_PATH := "res://Flandre/images/characters/spine/flandre_destroyer_standing.tres"
const CRACK_SFX_PATHS := [
	"res://Flandre/audio/sfx/crack_1.wav",
	"res://Flandre/audio/sfx/crack_2.wav",
	"res://Flandre/audio/sfx/crack_3.wav",
]
const SHATTER_SFX_PATH := "res://Flandre/audio/sfx/shatter.wav"
const NORMAL_VOICE_DIR := "res://Flandre/audio/voices/normal"
const DESTROYER_VOICE_DIR := "res://Flandre/audio/voices/destroyer"
const DESTROYER_SHATTER_VOICES := [
	"res://Flandre/audio/voices/destroyer/voice_1021002_074.ogg",
	"res://Flandre/audio/voices/destroyer/voice_1021002_099.ogg",
]

const NORMAL_REACTIONS := [
	["402_Smile", "502_Smile"],
	["406_Seriously", "506_Seriously"],
	["407_Angry2", "507_Angry2"],
]
const DESTROYER_REACTIONS := [
	["408_Madness", "508_Madness"],
	["409_Madness2", "509_Madness2"],
	["402_Smile", "502_Smile"],
	["403_Angry", "503_Angry"],
]

const NORMAL_SPINE_POS := Vector2(-50.0, -50.0)
const NORMAL_SPINE_SCALE := Vector2(0.95, 0.95)
const DESTROYER_SPINE_POS := Vector2(-35.0, -40.0)
const DESTROYER_SPINE_SCALE := Vector2(0.86, 0.86)

@onready var _background: TextureRect = get_node_or_null("%Background")
@onready var _spine_anchor: Control = get_node_or_null("%SpineAnchor")
@onready var _spine: SpineSprite = get_node_or_null("%StandingSpine")
@onready var _crack_overlay: Control = get_node_or_null("%CrackOverlay")

var _blink_timer: float = 2.4
var _reaction_reset_timer: float = 0.0
var _click_count: int = 0
var _is_destroyer: bool = false
var _destroyer_click_idx: int = 0
var _shake_timer: float = 0.0
var _shake_strength: float = 0.0
var _base_spine_pos: Vector2 = NORMAL_SPINE_POS
var _base_spine_scale: Vector2 = NORMAL_SPINE_SCALE
var _bounce_tween: Tween = null

var _sfx_player: AudioStreamPlayer
var _voice_player: AudioStreamPlayer
var _normal_voices: Array = []
var _destroyer_voices: Array = []
var _last_voice_idx: int = -1
var _destroyer_res: SpineSkeletonDataResource = null


func _ready() -> void:
	var bus := _resolve_sfx_bus()
	_sfx_player = AudioStreamPlayer.new()
	_sfx_player.name = "CrackSfxPlayer"
	_sfx_player.bus = bus
	add_child(_sfx_player)

	_voice_player = AudioStreamPlayer.new()
	_voice_player.name = "VoicePlayer"
	_voice_player.bus = bus
	add_child(_voice_player)

	_normal_voices = _scan_audio_streams(NORMAL_VOICE_DIR)
	_destroyer_voices = _scan_audio_streams(DESTROYER_VOICE_DIR)
	_destroyer_res = ResourceLoader.load(DESTROYER_STANDING_PATH) as SpineSkeletonDataResource

	if _spine != null:
		_base_spine_pos = _spine.position
		_base_spine_scale = _spine.scale
		var state := _spine.get_animation_state()
		if state != null:
			state.set_animation("101_Idle", true, 0)


func _process(delta: float) -> void:
	if _spine == null:
		return

	# 屏幕震动反馈
	if _shake_timer > 0.0:
		_shake_timer = maxf(0.0, _shake_timer - delta)
		var mag := _shake_strength * (_shake_timer / 0.35)
		var offset := Vector2(randf_range(-mag, mag), randf_range(-mag, mag))
		_spine.position = _base_spine_pos + offset
		if _background != null:
			_background.position = offset * 0.45
		if _shake_timer <= 0.0:
			_spine.position = _base_spine_pos
			if _background != null:
				_background.position = Vector2.ZERO

	# 点击表情恢复至待机眨眼
	if _reaction_reset_timer > 0.0:
		_reaction_reset_timer -= delta
		if _reaction_reset_timer <= 0.0:
			var st := _spine.get_animation_state()
			if st != null:
				st.clear_track(2)
				if _is_destroyer:
					st.set_animation("401_Idle", false, 1)
				else:
					st.set_animation("401_Idle", false, 1)
			_blink_timer = randf_range(2.2, 4.0)
		return

	_blink_timer -= delta
	if _blink_timer <= 0.0:
		_blink_timer = randf_range(3.0, 5.5)
		var state := _spine.get_animation_state()
		if state != null:
			state.set_animation("401_Idle", false, 1)


func _input(event: InputEvent) -> void:
	if not is_visible_in_tree():
		return
	if not (event is InputEventMouseButton):
		return
	var mb := event as InputEventMouseButton
	if mb.button_index != MOUSE_BUTTON_LEFT or not mb.pressed:
		return
	if not _is_click_on_flandre(mb.position):
		return
	_on_flandre_clicked(mb.position)


func _is_click_on_flandre(screen_pos: Vector2) -> bool:
	if _spine == null:
		return false

	# 避让前景按钮/控件（例如角色选择栏、出发按钮、返回按钮、进阶面板等）
	var vp := get_viewport()
	if vp != null:
		var hovered := vp.gui_get_hovered_control()
		if hovered != null and hovered != self and not is_ancestor_of(hovered):
			if hovered is BaseButton or hovered.mouse_filter == Control.MOUSE_FILTER_STOP:
				return false

	# 计算芙兰立绘当前的屏幕包围盒
	var hit_rect := _get_spine_screen_rect()
	return hit_rect.has_point(screen_pos)


func _get_spine_screen_rect() -> Rect2:
	var fallback_center := Vector2(size.x * 0.60, size.y * 0.52)
	if _spine_anchor != null:
		fallback_center = _spine_anchor.global_position
	var fallback := Rect2(fallback_center - Vector2(280.0, 380.0), Vector2(560.0, 760.0))

	if _spine == null:
		return fallback
	var skel := _spine.get_skeleton()
	if skel == null:
		return fallback
	var local_b: Rect2 = skel.get_bounds()
	if local_b.size.x < 10.0 or local_b.size.y < 10.0:
		return fallback

	var xform := _spine.get_global_transform_with_canvas()
	var p1 := xform * local_b.position
	var p2 := xform * (local_b.position + local_b.size)
	var rect := Rect2(
		Vector2(minf(p1.x, p2.x), minf(p1.y, p2.y)),
		Vector2(absf(p2.x - p1.x), absf(p2.y - p1.y))
	)
	# 略微收缩边缘空白，避免点到远处透明区域误触
	return rect.grow(-40.0)


func _on_flandre_clicked(click_pos: Vector2) -> void:
	_click_count += 1

	if not _is_destroyer:
		if _click_count < 4:
			var stage := _click_count
			var pair: Array = NORMAL_REACTIONS[mini(stage - 1, NORMAL_REACTIONS.size() - 1)]
			_play_standing_reaction(pair[0], pair[1], 1.5)
			_play_voice_from_pool(_normal_voices)
			_play_sfx(CRACK_SFX_PATHS[mini(stage - 1, CRACK_SFX_PATHS.size() - 1)])
			_play_bounce(1.0 + stage * 0.022)
			_trigger_shake(7.0 + stage * 5.0, 0.22 + stage * 0.04)
			if _crack_overlay != null and _crack_overlay.has_method("add_crack_stage"):
				var local_click := click_pos - _crack_overlay.global_position
				_crack_overlay.add_crack_stage(local_click, stage)
		else:
			_transform_to_destroyer(click_pos)
	else:
		var pair: Array = DESTROYER_REACTIONS[_destroyer_click_idx % DESTROYER_REACTIONS.size()]
		_destroyer_click_idx += 1
		_play_standing_reaction(pair[0], pair[1], 1.7)
		_play_voice_from_pool(_destroyer_voices)
		_play_bounce(1.045)
		_trigger_shake(8.0, 0.18)


func _transform_to_destroyer(click_pos: Vector2) -> void:
	_is_destroyer = true
	_play_sfx(SHATTER_SFX_PATH)
	_trigger_shake(26.0, 0.36)

	if _crack_overlay != null and _crack_overlay.has_method("trigger_shatter"):
		var local_click := click_pos - _crack_overlay.global_position
		_crack_overlay.trigger_shatter(local_click)

	if _spine != null and _destroyer_res != null:
		_spine.set_skeleton_data_res(_destroyer_res)
		_base_spine_pos = DESTROYER_SPINE_POS
		_base_spine_scale = DESTROYER_SPINE_SCALE
		_spine.position = _base_spine_pos
		_spine.scale = _base_spine_scale
		var state := _spine.get_animation_state()
		if state != null:
			state.set_animation("101_Idle", true, 0)
		_play_standing_reaction("408_Madness", "508_Madness", 2.2)

	if _background != null:
		var bg_tw := create_tween()
		bg_tw.tween_property(_background, "modulate", Color(0.88, 0.56, 0.60, 1.0), 0.35)

	_play_bounce(1.10)
	var awaken_pool: Array = []
	for p in DESTROYER_SHATTER_VOICES:
		if ResourceLoader.exists(p):
			awaken_pool.append(p)
	_play_voice_from_pool(awaken_pool if not awaken_pool.is_empty() else _destroyer_voices)


func _play_standing_reaction(expr_anim: String, talk_anim: String, hold_sec: float) -> void:
	if _spine == null:
		return
	var data := _spine.get_skeleton_data_res()
	var state := _spine.get_animation_state()
	if data == null or state == null:
		return
	if data.find_animation(expr_anim) != null:
		state.set_animation(expr_anim, false, 1)
	if data.find_animation(talk_anim) != null:
		state.set_animation(talk_anim, false, 2)
	_reaction_reset_timer = hold_sec


func _play_bounce(peak_mult: float) -> void:
	if _spine == null:
		return
	if _bounce_tween != null and _bounce_tween.is_valid():
		_bounce_tween.kill()
	_spine.scale = _base_spine_scale * peak_mult
	_bounce_tween = create_tween()
	_bounce_tween.set_trans(Tween.TRANS_BACK)
	_bounce_tween.set_ease(Tween.EASE_OUT)
	_bounce_tween.tween_property(_spine, "scale", _base_spine_scale, 0.28)


func _trigger_shake(strength: float, duration: float) -> void:
	_shake_strength = strength
	_shake_timer = duration


func _play_sfx(path: String) -> void:
	if _sfx_player == null or not ResourceLoader.exists(path):
		return
	var stream := ResourceLoader.load(path) as AudioStream
	if stream != null:
		_sfx_player.stream = stream
		_sfx_player.play()


func _play_voice_from_pool(pool: Array) -> void:
	if _voice_player == null or pool.is_empty():
		return
	if not bool(ProjectSettings.get_setting("flandre/voice_enabled", true)):
		return
	var vol_db := float(ProjectSettings.get_setting("flandre/voice_volume_db", 0.0))
	if vol_db <= -79.0:
		return
	var idx := randi() % pool.size()
	if pool.size() > 1 and idx == _last_voice_idx:
		idx = (idx + 1) % pool.size()
	_last_voice_idx = idx
	var stream := ResourceLoader.load(pool[idx]) as AudioStream
	if stream != null:
		_voice_player.volume_db = vol_db
		_voice_player.stream = stream
		_voice_player.play()
		var len_sec := stream.get_length()
		if len_sec > 0.0:
			_reaction_reset_timer = maxf(_reaction_reset_timer, clampf(len_sec, 1.4, 3.2))


func _resolve_sfx_bus() -> StringName:
	for candidate in ["SFX", "Sfx", "sfx"]:
		if AudioServer.get_bus_index(candidate) >= 0:
			return StringName(candidate)
	return &"Master"


func _scan_audio_streams(dir_path: String) -> Array:
	var results: Array = []
	var seen := {}
	var dir := DirAccess.open(dir_path)
	if dir == null:
		return results
	dir.list_dir_begin()
	var fname := dir.get_next()
	while fname != "":
		if not dir.current_is_dir():
			var clean := fname
			if clean.ends_with(".import"):
				clean = clean.substr(0, clean.length() - 7)
			var lower := clean.to_lower()
			if lower.ends_with(".wav") or lower.ends_with(".ogg") or lower.ends_with(".mp3"):
				var full := dir_path + "/" + clean
				if not seen.has(full) and ResourceLoader.exists(full):
					seen[full] = true
					results.append(full)
		fname = dir.get_next()
	dir.list_dir_end()
	results.sort()
	return results
