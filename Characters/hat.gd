extends Node2D
## A hat worn on the player sprite (16x32 frames, centred).
## Sprites come from Art/hats/<id>.png (made by Tools/pixelart/make_art.ps1);
## lamps, gems and the propeller are animated here on top of them. A hat with
## no sprite falls back to the shapes in _draw_shape().
##
## Everything is drawn in "hat space" (see Tools/pixelart/Hats.cs), which is
## shifted down by SIT so the hats rest on the hair (top of hair is y = -9 on
## standing frames), plus _bob, which follows the sprite's walk-cycle bounce.

## Top-left corner of a hat sprite in hat space.
const SPRITE_ORIGIN := Vector2(-11, -20)
const SIT := 4.0
const ANIMATED := ["helmet", "goldhelm", "crown", "beanie"]

var hat_id: String = "helmet"
var _time: float = 0.0
var _bob: float = 0.0

## First hair row of every frame of the character sheet (-1 if empty), so the
## hat can follow the head as it bobs. Built once per sheet.
static var _hair_rows: PackedInt32Array = PackedInt32Array()
static var _hair_sheet: Texture2D = null


func _process(delta: float) -> void:
	_time += delta
	var f = get_parent().get("facing")
	if f != null:
		scale.x = -1.0 if float(f) < 0.0 else 1.0
	var bob := _frame_bob()
	if bob != _bob:
		_bob = bob
		queue_redraw()
	if hat_id in ANIMATED:
		queue_redraw()


func set_hat(id: String) -> void:
	hat_id = id
	queue_redraw()


func _draw() -> void:
	draw_set_transform(Vector2(0, SIT + _bob))
	var tex := Game.art("res://Art/hats/%s.png" % hat_id)
	if tex == null:
		_draw_shape()
		return
	draw_texture(tex, SPRITE_ORIGIN)
	match hat_id:
		"helmet", "goldhelm":
			# Lamp lens pulses; gold lamps shine blue-white.
			var glow := 0.35 + 0.3 * sin(_time * 6.0)
			var lamp := Color(1.0, 0.97, 0.7, glow) if hat_id == "helmet" else Color(0.7, 0.95, 1.0, glow)
			draw_rect(Rect2(-1, -12, 2, 2), lamp)
		"crown":
			var glow := 0.25 + 0.35 * sin(_time * 4.0)
			draw_rect(Rect2(0, -12, 1, 2), Color(0.55, 0.9, 1.0, glow))
			draw_rect(Rect2(-4, -11, 1, 1), Color(1.0, 0.5, 0.6, glow))
			draw_rect(Rect2(4, -11, 1, 1), Color(0.6, 1.0, 0.7, glow))
		"beanie":
			# The propeller sits on the stem at x = 0, y = -16.
			var spin := roundi(absf(cos(_time * 18.0)) * 5.0)
			draw_rect(Rect2(-spin, -17, spin * 2 + 1, 1), Color(1.0, 0.85, 0.2))
			draw_rect(Rect2(0, -17, 1, 1), Color(0.35, 0.35, 0.4))


## How far the head has dropped below its standing position this frame.
func _frame_bob() -> float:
	var parent := get_parent()
	var sprite := parent as Sprite2D
	if sprite == null and parent != null:
		sprite = parent.get_node_or_null("Sprite2D") as Sprite2D
	if sprite == null or sprite.texture == null:
		return 0.0
	if _hair_sheet != sprite.texture:
		_scan_hair_rows(sprite)
	if sprite.frame >= _hair_rows.size() or _hair_rows[sprite.frame] < 0 or _hair_rows[0] < 0:
		return 0.0
	var drop := _hair_rows[sprite.frame] - _hair_rows[0]
	# Ignore odd poses (attacks, ladders) rather than letting the hat jump.
	return float(drop) if absi(drop) <= 2 else 0.0


static func _scan_hair_rows(sprite: Sprite2D) -> void:
	_hair_sheet = sprite.texture
	_hair_rows = PackedInt32Array()
	var img := sprite.texture.get_image()
	if img == null:
		return
	if img.is_compressed():
		img.decompress()
	var fw := floori(img.get_width() / float(sprite.hframes))
	var fh := floori(img.get_height() / float(sprite.vframes))
	for i in sprite.hframes * sprite.vframes:
		var ox := (i % sprite.hframes) * fw
		var oy := floori(i / float(sprite.hframes)) * fh
		var row := -1
		for y in fh:
			var solid := 0
			for x in fw:
				if img.get_pixel(ox + x, oy + y).a > 0.5:
					solid += 1
			# The first row that is more than a stray tuft of hair.
			if solid >= 4:
				row = y
				break
		_hair_rows.append(row)


## Fallback when a hat has no sprite in Art/hats.
func _draw_shape() -> void:
	match hat_id:
		"helmet":
			var yellow := Color(0.95, 0.75, 0.15)
			draw_colored_polygon(PackedVector2Array([Vector2(-6, -8), Vector2(-5, -12), Vector2(-2, -14), Vector2(2, -14), Vector2(5, -12), Vector2(6, -8)]), yellow)
			draw_rect(Rect2(-7, -9, 14, 2), yellow.darkened(0.25))
			draw_rect(Rect2(-1.5, -13, 3, 3), Color(0.25, 0.25, 0.28))
			draw_rect(Rect2(-1, -12.5, 2, 2), Color(1.0, 0.95, 0.6, 0.8 + 0.2 * sin(_time * 6.0)))
		"cap":
			var cloth := Color(0.4, 0.36, 0.3)
			draw_colored_polygon(PackedVector2Array([Vector2(-6, -9), Vector2(-5, -13), Vector2(4, -13), Vector2(6, -10), Vector2(8, -9)]), cloth)
			draw_line(Vector2(-6, -9), Vector2(8, -9), cloth.darkened(0.35), 1.0)
		"bandana":
			var red := Color(0.8, 0.2, 0.2)
			draw_colored_polygon(PackedVector2Array([Vector2(-6, -9), Vector2(-5, -13), Vector2(5, -13), Vector2(6, -9)]), red)
			draw_colored_polygon(PackedVector2Array([Vector2(5, -10), Vector2(9, -8), Vector2(8, -6)]), red.darkened(0.2))
			draw_rect(Rect2(-3, -12, 1, 1), Color(1, 1, 1, 0.8))
			draw_rect(Rect2(2, -11, 1, 1), Color(1, 1, 1, 0.8))
		"flower":
			var c := Vector2(4, -12)
			for i in 5:
				draw_circle(c + Vector2.from_angle(i * TAU / 5.0) * 2.0, 1.4, Color(1.0, 0.55, 0.75))
			draw_circle(c, 1.2, Color(1.0, 0.85, 0.2))
		"tophat":
			var black := Color(0.12, 0.11, 0.13)
			draw_rect(Rect2(-7, -10, 14, 2), black)
			draw_rect(Rect2(-4.5, -19, 9, 9), black)
			draw_rect(Rect2(-4.5, -12, 9, 2), Color(0.6, 0.15, 0.2))
		"skull":
			var bone := Color(0.88, 0.83, 0.72)
			draw_colored_polygon(PackedVector2Array([Vector2(-6, -8), Vector2(-6, -12), Vector2(-3, -15), Vector2(3, -15), Vector2(6, -12), Vector2(6, -8)]), bone)
			draw_rect(Rect2(-4, -12, 2, 2), Color(0.2, 0.15, 0.12))
			draw_rect(Rect2(2, -12, 2, 2), Color(0.2, 0.15, 0.12))
			draw_line(Vector2(-6, -8), Vector2(-8, -5), bone.darkened(0.2), 1.0)
			draw_line(Vector2(6, -8), Vector2(8, -5), bone.darkened(0.2), 1.0)
		"beanie":
			var red := Color(0.85, 0.2, 0.2)
			var blue := Color(0.2, 0.45, 0.9)
			var yellow := Color(1.0, 0.85, 0.2)
			draw_colored_polygon(PackedVector2Array([Vector2(-6, -9), Vector2(-5, -12), Vector2(-2, -14), Vector2(2, -14), Vector2(5, -12), Vector2(6, -9)]), red)
			draw_colored_polygon(PackedVector2Array([Vector2(-2, -14), Vector2(2, -14), Vector2(1, -9), Vector2(-1, -9)]), blue)
			draw_rect(Rect2(-6, -9.5, 12, 1.5), yellow)
			draw_line(Vector2(0, -14), Vector2(0, -16), Color(0.3, 0.3, 0.3), 1.0)
			var spin := absf(cos(_time * 18.0)) * 5.0
			draw_line(Vector2(-spin, -16.5), Vector2(spin, -16.5), yellow, 1.5)
		"goldhelm":
			var gold := Color(1.0, 0.82, 0.3)
			draw_colored_polygon(PackedVector2Array([Vector2(-6, -8), Vector2(-5, -12), Vector2(-2, -14), Vector2(2, -14), Vector2(5, -12), Vector2(6, -8)]), gold)
			draw_rect(Rect2(-7, -9, 14, 2), gold.darkened(0.25))
			draw_line(Vector2(-3, -13), Vector2(-1, -13), Color(1, 1, 0.9, 0.9), 1.0)
			draw_rect(Rect2(-1.5, -13, 3, 3), Color(0.25, 0.2, 0.1))
			draw_rect(Rect2(-1, -12.5, 2, 2), Color(0.6, 0.9, 1.0, 0.8 + 0.2 * sin(_time * 6.0)))
		"crown":
			var gold := Color(0.95, 0.8, 0.3)
			draw_colored_polygon(PackedVector2Array([Vector2(-5, -9), Vector2(-5, -14), Vector2(-3, -11), Vector2(0, -15), Vector2(3, -11), Vector2(5, -14), Vector2(5, -9)]), gold)
			var glow := 0.75 + 0.25 * sin(_time * 4.0)
			draw_rect(Rect2(-0.5, -12, 1.5, 1.5), Color(0.4, 0.85, 1.0, glow))
			draw_rect(Rect2(-4, -11, 1, 1), Color(1.0, 0.3, 0.4, glow))
			draw_rect(Rect2(3.5, -11, 1, 1), Color(0.5, 1.0, 0.6, glow))
