extends Node2D
## Biscuit the mine dog. Trots after the player; every so often runs off,
## digs at the floor and leaves a little find to pick up.

signal dug_up(spot_pos)   # the mine places a pickup here

const SPEED := 110.0
const FOLLOW_GAP := 16.0
const DIG_TIME := 1.6

var mine        # the Levels/mine.gd node
var _state: String = "follow"   # follow, run, dig, sit
var _target := Vector2.ZERO
var _timer: float = 0.0
var _time: float = 0.0
var _facing: float = 1.0
var _moving: bool = false
var _next_find: float = 0.0


func _ready() -> void:
	z_index = 4
	_next_find = randf_range(18.0, 30.0)


func _process(delta: float) -> void:
	_time += delta
	queue_redraw()
	if mine == null or mine.busy:
		_moving = false
		return
	var player_pos: Vector2 = mine.player.position
	_moving = false
	match _state:
		"follow", "sit":
			var behind := player_pos + Vector2(-float(mine.player.facing) * FOLLOW_GAP, 6.0)
			if position.distance_to(behind) > 6.0:
				_move_to(behind, delta, SPEED * (1.6 if position.distance_to(behind) > 80.0 else 1.0))
				_state = "follow"
			else:
				_state = "sit"
			# Teleport back if we got stuck far behind (e.g. after a long run).
			if position.distance_to(player_pos) > 260.0:
				position = player_pos
			_next_find -= delta
			if _next_find <= 0.0:
				_next_find = randf_range(25.0, 45.0)
				var spot: Vector2 = mine.pet_dig_spot()
				if spot != Vector2.INF:
					_target = spot
					_state = "run"
					Sfx.play("bark", randf_range(0.95, 1.1), -10.0)
		"run":
			_move_to(_target, delta, SPEED * 1.3)
			if position.distance_to(_target) < 3.0:
				_state = "dig"
				_timer = DIG_TIME
		"dig":
			_timer -= delta
			if _timer <= 0.0:
				dug_up.emit(_target)
				Sfx.play("bark", 1.15, -12.0)
				_state = "follow"


func _move_to(goal: Vector2, delta: float, speed: float) -> void:
	var step := goal - position
	if absf(step.x) > 0.5:
		_facing = signf(step.x)
	position = position.move_toward(goal, speed * delta)
	_moving = true


func _draw() -> void:
	var fur := Color(0.72, 0.5, 0.28)
	var dark := fur.darkened(0.35)
	var f := _facing
	var hop := absf(sin(_time * 14.0)) * 1.5 if _moving else 0.0
	var dig := _state == "dig"
	# Body and legs
	var body := Vector2(0, -4 - hop)
	draw_rect(Rect2(body + Vector2(-5, -2.5), Vector2(10, 5)), fur)
	var step := sin(_time * 18.0) * 1.5 if _moving else 0.0
	for x in [-4.0, -2.0, 2.0, 4.0]:
		var swing := step if x * f > 0 else -step
		if dig and x * f > 0:
			swing = sin(_time * 30.0) * 2.0
		draw_line(Vector2(x + swing, -2 - hop), Vector2(x + swing, 1), dark, 1.5)
	# Head
	var head := body + Vector2(5.5 * f, -3.5 + (2.5 if dig else 0.0))
	draw_circle(head, 3.2, fur)
	draw_rect(Rect2(head + Vector2(1.8 * f - (1.5 if f < 0 else 0.0), 0), Vector2(1.5, 1.5)), Color(0.1, 0.07, 0.06))
	draw_rect(Rect2(head + Vector2((0.5 if f > 0 else -1.5), -1.5), Vector2(1, 1)), Color(0.05, 0.04, 0.04))
	draw_colored_polygon(PackedVector2Array([head + Vector2(-1.5 * f, -2), head + Vector2(-3.5 * f, 1.5), head + Vector2(-0.5 * f, 0)]), dark)
	# Tail (wags when sitting or happy)
	var wag := sin(_time * (20.0 if _state == "sit" else 8.0)) * 2.5
	var tail_base := body + Vector2(-5 * f, -1)
	draw_line(tail_base, tail_base + Vector2(-3 * f, -3 + wag), fur, 1.5)
	if dig:
		for i in 3:
			var p := head + Vector2(randf_range(-3, 3), randf_range(1, 4))
			draw_rect(Rect2(p, Vector2(1, 1)), Color(0.6, 0.5, 0.35, 0.8))
