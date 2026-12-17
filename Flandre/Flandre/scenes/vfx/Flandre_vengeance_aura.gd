extends Node2D

# 芙兰朵露战斗复仇形态红色斗气缠绕特效控制器（纯斗气粒子 + 爆发冲击波，无魔法阵）。

@onready var _dark_mist: CPUParticles2D = get_node_or_null("DarkMist")
@onready var _aura_flames: CPUParticles2D = get_node_or_null("AuraFlames")
@onready var _front_wisps: CPUParticles2D = get_node_or_null("FrontWisps")
@onready var _rising_sparks: CPUParticles2D = get_node_or_null("RisingSparks")
@onready var _burst_ring: Sprite2D = get_node_or_null("BurstRing")
@onready var _burst_sparks: CPUParticles2D = get_node_or_null("BurstSparks")

var _active: bool = false
var _burst_tween: Tween = null


func _ready() -> void:
	_apply_emitting(_active)
	if _burst_ring != null:
		_burst_ring.visible = false
	if _burst_sparks != null:
		_burst_sparks.emitting = false


func set_aura_active(active: bool) -> void:
	_active = active
	_apply_emitting(active)


func play_burst() -> void:
	if _burst_sparks != null:
		_burst_sparks.restart()
		_burst_sparks.emitting = true

	if _burst_ring != null:
		if _burst_tween != null and _burst_tween.is_valid():
			_burst_tween.kill()
		_burst_ring.visible = true
		_burst_ring.scale = Vector2(0.28, 0.28)
		_burst_ring.rotation = randf_range(-0.4, 0.4)
		_burst_ring.modulate = Color(1.6, 0.22, 0.28, 0.95)

		_burst_tween = create_tween()
		_burst_tween.set_parallel(true)
		_burst_tween.tween_property(_burst_ring, "scale", Vector2(3.3, 3.3), 0.44) \
			.set_trans(Tween.TRANS_CUBIC) \
			.set_ease(Tween.EASE_OUT)
		_burst_tween.tween_property(_burst_ring, "rotation", _burst_ring.rotation + 0.85, 0.44) \
			.set_trans(Tween.TRANS_QUAD) \
			.set_ease(Tween.EASE_OUT)
		_burst_tween.tween_property(_burst_ring, "modulate:a", 0.0, 0.44) \
			.set_trans(Tween.TRANS_QUAD) \
			.set_ease(Tween.EASE_IN)
		_burst_tween.chain().tween_callback(_hide_burst_ring)


func _hide_burst_ring() -> void:
	if _burst_ring != null and is_instance_valid(_burst_ring):
		_burst_ring.visible = false


func _apply_emitting(emitting: bool) -> void:
	if _dark_mist != null:
		_dark_mist.emitting = emitting
	if _aura_flames != null:
		_aura_flames.emitting = emitting
	if _front_wisps != null:
		_front_wisps.emitting = emitting
	if _rising_sparks != null:
		_rising_sparks.emitting = emitting
