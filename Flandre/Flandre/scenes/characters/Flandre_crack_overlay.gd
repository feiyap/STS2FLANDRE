extends Control

# 绘制选人界面的递进屏幕裂纹与碎裂飞散玻璃碎片特效。

var _cracks: Array = []          # 每个元素为 { "points": PackedVector2Array, "width": float, "stage": int }
var _shards: Array = []          # 碎裂后的玻璃碎片物理粒子
var _crack_stage: int = 0
var _flash_alpha: float = 0.0
var _flash_color: Color = Color(1.0, 0.18, 0.24, 1.0)
var _pulse_time: float = 0.0
var _shattering: bool = false
var _rng := RandomNumberGenerator.new()


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_rng.randomize()


func add_crack_stage(origin: Vector2, stage: int) -> void:
	_crack_stage = stage
	_shattering = false
	_shards.clear()

	var vp_size := size
	if vp_size.x < 10.0 or vp_size.y < 10.0:
		vp_size = get_viewport_rect().size

	var clamped := Vector2(
		clampf(origin.x, vp_size.x * 0.1, vp_size.x * 0.9),
		clampf(origin.y, vp_size.y * 0.1, vp_size.y * 0.9)
	)

	var ray_count: int = 6 + stage * 4
	var min_len: float = 180.0 + stage * 150.0
	var max_len: float = 340.0 + stage * 300.0
	var base_width: float = 1.8 + stage * 0.65

	var ring_points: Array = []
	for i in range(ray_count):
		var angle := (TAU * float(i) / float(ray_count)) + _rng.randf_range(-0.22, 0.22)
		var total_len := _rng.randf_range(min_len, max_len)
		var pts := _build_jagged_ray(clamped, angle, total_len, 6 + stage * 2, 18.0 + stage * 7.0)
		_cracks.append({"points": pts, "width": base_width, "stage": stage})

		if pts.size() >= 3:
			ring_points.append(pts[mini(2, pts.size() - 1)])
			if stage >= 2 and pts.size() >= 5:
				ring_points.append(pts[mini(4, pts.size() - 1)])

		# 从主裂纹中段分叉出细裂纹
		var branch_count := 1 if stage == 1 else (2 if stage == 2 else 3)
		for b in range(branch_count):
			if pts.size() < 3:
				break
			var idx := _rng.randi_range(1, pts.size() - 2)
			var b_angle := angle + _rng.randf_range(0.35, 1.05) * (1.0 if _rng.randf() > 0.5 else -1.0)
			var b_len := total_len * _rng.randf_range(0.28, 0.55)
			var b_pts := _build_jagged_ray(pts[idx], b_angle, b_len, 4 + stage, 12.0 + stage * 4.0)
			_cracks.append({"points": b_pts, "width": base_width * 0.62, "stage": stage})

	# 蛛网横向连接裂纹
	if ring_points.size() >= 3:
		for i in range(ring_points.size()):
			var a: Vector2 = ring_points[i]
			var b: Vector2 = ring_points[(i + 1) % ring_points.size()]
			if a.distance_to(b) < 340.0 + stage * 90.0:
				var mid := (a + b) * 0.5 + Vector2(_rng.randf_range(-14.0, 14.0), _rng.randf_range(-14.0, 14.0))
				var web := PackedVector2Array([a, mid, b])
				_cracks.append({"points": web, "width": base_width * 0.52, "stage": stage})

	_flash_color = Color(1.0, 0.25, 0.30, 1.0)
	_flash_alpha = 0.16 + stage * 0.08
	queue_redraw()


func trigger_shatter(origin: Vector2) -> void:
	_cracks.clear()
	_crack_stage = 0
	_shattering = true
	_shards.clear()

	var vp_size := size
	if vp_size.x < 10.0 or vp_size.y < 10.0:
		vp_size = get_viewport_rect().size

	var center := Vector2(
		clampf(origin.x, vp_size.x * 0.15, vp_size.x * 0.85),
		clampf(origin.y, vp_size.y * 0.15, vp_size.y * 0.85)
	)

	# 生成 40 块玻璃碎片向四周爆裂飞散
	for i in range(40):
		var spawn_pos: Vector2
		if i < 18:
			var r := _rng.randf_range(20.0, 340.0)
			var a := _rng.randf_range(0.0, TAU)
			spawn_pos = center + Vector2(cos(a), sin(a)) * r
		else:
			spawn_pos = Vector2(_rng.randf_range(0.0, vp_size.x), _rng.randf_range(0.0, vp_size.y))

		var dir := (spawn_pos - center)
		if dir.length_squared() < 1.0:
			dir = Vector2(_rng.randf_range(-1.0, 1.0), _rng.randf_range(-1.0, 1.0))
		dir = dir.normalized()

		var speed := _rng.randf_range(380.0, 1280.0)
		var shard_r := _rng.randf_range(22.0, 74.0)
		var poly := PackedVector2Array()
		var verts := _rng.randi_range(3, 5)
		for v in range(verts):
			var va := TAU * float(v) / float(verts) + _rng.randf_range(-0.35, 0.35)
			var vr := shard_r * _rng.randf_range(0.45, 1.15)
			poly.append(Vector2(cos(va) * vr, sin(va) * vr))

		var tint := Color(1.0, 0.88, 0.92, 0.82) if _rng.randf() > 0.35 else Color(1.0, 0.28, 0.36, 0.78)
		_shards.append({
			"pos": spawn_pos,
			"vel": dir * speed + Vector2(_rng.randf_range(-140.0, 140.0), _rng.randf_range(-280.0, -40.0)),
			"rot": _rng.randf_range(0.0, TAU),
			"ang_vel": _rng.randf_range(-9.5, 9.5),
			"poly": poly,
			"color": tint,
			"life": 0.0,
			"max_life": _rng.randf_range(1.05, 1.55),
		})

	_flash_color = Color(1.0, 0.92, 0.94, 1.0)
	_flash_alpha = 0.88
	queue_redraw()


func _build_jagged_ray(start: Vector2, angle: float, total_len: float, segments: int, jitter: float) -> PackedVector2Array:
	var pts := PackedVector2Array([start])
	var cur := start
	var cur_angle := angle
	var step := total_len / float(maxi(1, segments))
	for s in range(segments):
		cur_angle += _rng.randf_range(-0.26, 0.26)
		var seg_len := step * _rng.randf_range(0.75, 1.25)
		var perp := Vector2(-sin(cur_angle), cos(cur_angle)) * _rng.randf_range(-jitter, jitter)
		cur = cur + Vector2(cos(cur_angle), sin(cur_angle)) * seg_len + perp * 0.35
		pts.append(cur)
	return pts


func _process(delta: float) -> void:
	var dirty := false
	if _flash_alpha > 0.001:
		_flash_alpha = maxf(0.0, _flash_alpha - delta * 1.85)
		dirty = true

	if _crack_stage > 0:
		_pulse_time += delta
		dirty = true

	if _shattering:
		var alive: Array = []
		for sh in _shards:
			sh["life"] += delta
			if sh["life"] < sh["max_life"]:
				sh["vel"].y += 1450.0 * delta
				sh["pos"] += sh["vel"] * delta
				sh["rot"] += sh["ang_vel"] * delta
				alive.append(sh)
		_shards = alive
		if _shards.is_empty():
			_shattering = false
		dirty = true

	if dirty:
		queue_redraw()


func _draw() -> void:
	# 1. 第 2~3 阶段边缘红光警示压暗
	if _crack_stage >= 2:
		var pulse := 0.5 + 0.5 * sin(_pulse_time * (5.0 if _crack_stage >= 3 else 3.0))
		var rim_alpha := (0.08 if _crack_stage == 2 else 0.16) + pulse * 0.06
		draw_rect(Rect2(Vector2.ZERO, size), Color(0.75, 0.04, 0.10, rim_alpha), true)

	# 2. 绘制递进裂纹（底层暗影 -> 猩红辉光 -> 高亮玻璃核心）
	var glow_boost := 0.72 + 0.28 * sin(_pulse_time * 6.0)
	for crack in _cracks:
		var pts: PackedVector2Array = crack["points"]
		var w: float = crack["width"]
		if pts.size() < 2:
			continue
		draw_polyline(pts, Color(0.06, 0.0, 0.02, 0.65), w * 2.3, true)
		draw_polyline(pts, Color(1.0, 0.14, 0.24, 0.58 * glow_boost), w * 1.45, true)
		draw_polyline(pts, Color(1.0, 0.94, 0.96, 0.95), maxf(1.0, w * 0.58), true)

	# 3. 碎裂玻璃飞散碎片
	for sh in _shards:
		var t: float = clampf(sh["life"] / sh["max_life"], 0.0, 1.0)
		var alpha := (1.0 - t * t)
		var base_col: Color = sh["color"]
		var fill_col := Color(base_col.r, base_col.g, base_col.b, base_col.a * alpha)
		var edge_col := Color(1.0, 0.96, 0.98, 0.95 * alpha)
		var crimson_edge := Color(1.0, 0.18, 0.28, 0.75 * alpha)

		var pos: Vector2 = sh["pos"]
		var rot: float = sh["rot"]
		var poly: PackedVector2Array = sh["poly"]
		var xform_pts := PackedVector2Array()
		for p in poly:
			xform_pts.append(pos + p.rotated(rot))
		if xform_pts.size() >= 3:
			draw_colored_polygon(xform_pts, fill_col)
			var outline := xform_pts.duplicate()
			outline.append(xform_pts[0])
			draw_polyline(outline, crimson_edge, 3.0, true)
			draw_polyline(outline, edge_col, 1.4, true)

	# 4. 撞击/碎裂瞬间闪光
	if _flash_alpha > 0.001:
		draw_rect(Rect2(Vector2.ZERO, size), Color(_flash_color.r, _flash_color.g, _flash_color.b, _flash_alpha), true)
