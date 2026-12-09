extends Node2D
## A little something lying on the floor (dug up by Biscuit). Walk over it
## to collect: "coins", "oil" or "geode".

var kind: String = "coins"
var amount: int = 10
var _time: float = 0.0


func _ready() -> void:
	z_index = 3
	_time = randf() * 5.0
	var m := CanvasItemMaterial.new()
	m.light_mode = CanvasItemMaterial.LIGHT_MODE_UNSHADED
	material = m


func _process(delta: float) -> void:
	_time += delta
	queue_redraw()


## Applies the find. Returns a short description for a message.
func collect() -> String:
	match kind:
		"oil":
			Game.oil = minf(Game.oil + float(amount), Game.oil_max())
			Game.changed.emit()
			return "a can of lamp oil (+%d oil)" % amount
		"geode":
			if Game.bag.size() < Game.pack_capacity():
				Game.add_to_bag("geode", 0)
				return "a geode"
			Game.money += 25
			Game.changed.emit()
			return "a geode, but your pack is full. Sold it on the spot for $25"
	Game.money += amount
	Game.changed.emit()
	return "$%d in old coins" % amount


func _draw() -> void:
	var glint := 0.6 + 0.4 * sin(_time * 4.0)
	var tex := Game.prop_texture("pickup_" + kind)
	if tex != null:
		draw_texture(tex, -tex.get_size() * 0.5 + Vector2(0, -1))
		draw_rect(Rect2(4, -6, 1, 1), Color(1, 1, 0.85, glint))
		return
	draw_circle(Vector2(0, 2), 4.0, Color(0.3, 0.22, 0.14, 0.8))  # dug soil
	match kind:
		"oil":
			draw_rect(Rect2(-2.5, -4, 5, 6), Color(0.75, 0.3, 0.2))
			draw_rect(Rect2(-1, -5.5, 2, 1.5), Color(0.5, 0.5, 0.55))
		"geode":
			draw_circle(Vector2(0, -1), 3.0, Color(0.55, 0.52, 0.48))
			draw_rect(Rect2(-0.5, -2, 1.5, 1.5), Color(0.75, 0.5, 1.0))
		_:
			draw_circle(Vector2(-1.5, 0), 2.0, Color(0.95, 0.78, 0.25))
			draw_circle(Vector2(1.5, -1), 2.0, Color(1.0, 0.85, 0.35))
	draw_rect(Rect2(2, -6, 1, 1), Color(1, 1, 0.85, glint))
