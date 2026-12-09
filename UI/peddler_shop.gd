extends Control
## Trading with Pip, the wandering peddler in the deep levels: supplies at a
## mark-up, and finds are bought for less than Mags pays.

signal closed

const UiTheme := preload("res://UI/ui_theme.gd")
const IconScript := preload("res://UI/treasure_icon.gd")
const BUY_MULT := 1.5     # Pip's mark-up on supplies
const SELL_MULT := 0.75   # what Pip pays compared with Mags
const LINES := [
	"Long way back to camp, isn't it? I'll make it worth your while. Mostly.",
	"Everything's for sale. Even the lamp oil. Especially the lamp oil.",
	"Mags pays better, sure. But Mags never comes down this far.",
	"Found anything shiny? I'm not fussy about where it came from.",
]

var _money: Label
var _list: VBoxContainer
var _done: bool = false


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(640, 440)
	panel.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	panel.grow_horizontal = Control.GROW_DIRECTION_BOTH
	panel.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(panel)
	var root := VBoxContainer.new()
	root.add_theme_constant_override("separation", 8)
	panel.add_child(root)

	var header := HBoxContainer.new()
	root.add_child(header)
	var title := Label.new()
	title.text = "Pip's Pack"
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	title.add_theme_color_override("font_color", UiTheme.GOLD)
	title.add_theme_font_size_override("font_size", Settings.title_size())
	header.add_child(title)
	_money = Label.new()
	_money.add_theme_color_override("font_color", UiTheme.GOLD)
	_money.add_theme_font_size_override("font_size", Settings.title_size())
	header.add_child(_money)

	var talk := Label.new()
	talk.text = "Pip: \"%s\"" % LINES[randi() % LINES.size()]
	talk.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	talk.custom_minimum_size = Vector2(600, 0)
	talk.add_theme_color_override("font_color", Color(0.75, 1.0, 0.8))
	root.add_child(talk)

	var scroll := ScrollContainer.new()
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(scroll)
	_list = VBoxContainer.new()
	_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_list.add_theme_constant_override("separation", 4)
	scroll.add_child(_list)

	var leave := Button.new()
	leave.text = "Leave"
	leave.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	leave.custom_minimum_size = Vector2(160, 0)
	leave.pressed.connect(_close)
	root.add_child(leave)

	Game.changed.connect(_refresh)
	_refresh()


func _heading(text: String) -> void:
	var l := Label.new()
	l.text = text
	l.add_theme_color_override("font_color", UiTheme.GOLD)
	_list.add_child(l)


func _row(text: String, price_text: String, button_text: String, enabled: bool, action: Callable, icon_item: Dictionary = {}, icon_name: String = "") -> void:
	var row := HBoxContainer.new()
	if icon_name != "" and Game.icon(icon_name) != null:
		var pic := TextureRect.new()
		pic.texture = Game.icon(icon_name)
		pic.custom_minimum_size = Vector2(26, 26)
		pic.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		pic.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
		row.add_child(pic)
	if not icon_item.is_empty():
		var icon = IconScript.new()
		icon.treasure_id = icon_item["id"]
		icon.shine = icon_item.get("shine", false)
		icon.quirk = icon_item.get("quirk", false)
		icon.custom_minimum_size = Vector2(26, 26)
		row.add_child(icon)
	var label := Label.new()
	label.text = text
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	if not icon_item.is_empty():
		label.add_theme_color_override("font_color", Game.rarity_color(Game.rarity_of(icon_item)))
	row.add_child(label)
	var price := Label.new()
	price.text = price_text
	row.add_child(price)
	var b := Button.new()
	b.text = button_text
	b.custom_minimum_size = Vector2(90, 0)
	b.disabled = not enabled
	b.pressed.connect(action)
	row.add_child(b)
	_list.add_child(row)


func _refresh() -> void:
	_money.text = "$%d" % Game.money
	for child in _list.get_children():
		_list.remove_child(child)
		child.queue_free()

	_heading("Supplies (Pip charges 50% more)")
	for id in Game.SUPPLIES:
		var cost := int(round(int(Game.SUPPLIES[id]["cost"]) * BUY_MULT))
		var have := Game.supply_count(id)
		_row("%s  (carrying %d)" % [Game.SUPPLIES[id]["name"], have], "$%d" % cost, "Buy",
			Game.money >= cost and have < Game.SUPPLY_MAX, _buy.bind(id), {}, id)
	var oil_cost := int(round(Game.OIL_REFILL_COST * BUY_MULT))
	_row("Fill your lantern  (%d%%)" % int(round(100.0 * Game.oil / Game.oil_max())), "$%d" % oil_cost, "Fill",
		Game.money >= oil_cost and Game.oil < Game.oil_max() - 0.5, _fill, {}, "oil")

	_heading("Sell your finds (Pip pays 75% of Mags' price)")
	if Game.bag.is_empty():
		var empty := Label.new()
		empty.text = "Your pack is empty."
		empty.add_theme_color_override("font_color", UiTheme.TEXT_DIM)
		_list.add_child(empty)
	for i in Game.bag.size():
		var item: Dictionary = Game.bag[i]
		var price := int(round(Game.sell_price(item) * SELL_MULT))
		_row(Game.item_label(item), "$%d" % price, "Sell", true, _sell.bind(i), item)
	if Game.bag.size() > 1:
		var total := 0
		for item in Game.bag:
			total += int(round(Game.sell_price(item) * SELL_MULT))
		_row("Everything in your pack", "$%d" % total, "Sell all", true, _sell_all)


func _buy(id: String) -> void:
	Sfx.play("buy" if Game.buy_supply(id, BUY_MULT) else "deny")


func _fill() -> void:
	Sfx.play("buy" if Game.refill_oil(BUY_MULT) else "deny")


func _sell(index: int) -> void:
	Sfx.play("coin", randf_range(0.95, 1.1))
	Game.sell(index, SELL_MULT)


func _sell_all() -> void:
	Sfx.play("coin")
	Game.sell_all(SELL_MULT)


func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		get_viewport().set_input_as_handled()
		_close()


func _close() -> void:
	if _done:
		return
	_done = true
	Game.changed.disconnect(_refresh)
	closed.emit()
	queue_free()
