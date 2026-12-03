extends Node2D
## Pip, a wandering peddler who sets up somewhere new in the deep levels
## each day. Sells supplies at a mark-up and buys finds cheaply, so you
## don't always have to climb back to camp.

var _time: float = 0.0


func _ready() -> void:
	z_index = 6
	_time = randf() * 5.0
	var glow := PointLight2D.new()
	glow.texture = Game.light_texture()
	glow.color = Color(0.7, 1.0, 0.75)
	glow.texture_scale = 0.8
	glow.energy = 0.9
	glow.position = Vector2(8, -14)
	add_child(glow)


func _process(delta: float) -> void:
	_time += delta
	queue_redraw()


func _draw() -> void:
	var cloak := Color(0.32, 0.36, 0.3)
	# Big pack
	draw_rect(Rect2(-9, -14, 8, 12), Color(0.5, 0.36, 0.2))
	draw_rect(Rect2(-10, -16, 10, 3), Color(0.4, 0.28, 0.16))
	draw_rect(Rect2(-8, -11, 2, 2), Color(0.8, 0.7, 0.3))
	# Hooded figure
	draw_colored_polygon(PackedVector2Array([Vector2(-4, 8), Vector2(-3, -6), Vector2(0, -12), Vector2(3, -6), Vector2(5, 8)]), cloak)
	draw_circle(Vector2(0.5, -7), 2.0, Color(0.1, 0.08, 0.08))
	draw_rect(Rect2(1, -7.5, 1, 1), Color(0.9, 1.0, 0.8))
	# Lantern on a stick, swaying
	var sway := sin(_time * 2.0) * 1.0
	draw_line(Vector2(3, -2), Vector2(8, -16), Color(0.45, 0.32, 0.18), 1.0)
	draw_rect(Rect2(6.5 + sway, -16, 3, 4), Color(0.75, 1.0, 0.75, 0.9))
