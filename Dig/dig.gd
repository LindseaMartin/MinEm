extends Control
## Full-screen dig minigame: the wall on the left, tools and status on the
## right. Emits `finished` with the treasures the player gets to keep.

signal finished(found)

const WallScript := preload("res://Dig/dig_wall.gd")
const IconScript := preload("res://UI/treasure_icon.gd")
const CanaryScript := preload("res://UI/canary.gd")
const FloatScript := preload("res://UI/float_text.gd")
const PopupScript := preload("res://UI/popup.gd")
const UiTheme := preload("res://UI/ui_theme.gd")
const WALL_SCALE := 2.0
const GUIDE := ("Click a cell to chip away one layer of stone. Tan soil is soft, dark soil is harder and grey rock costs extra.\n\n"
	+ "Free a treasure completely to claim it. Striking something that is already exposed damages it and lowers its price.\n\n"
	+ "Every strike weakens the wall. If stability reaches zero it collapses and you keep only what was fully uncovered.\n\n"
	+ "Tools: 1 Pick (careful), 2 Hammer (fast but rough), 3 Scan (shows treasure and gas), 4 Timber Prop, 5 Dynamite.\n\n"
	+ "Cracked cells are fault lines and cost a lot of stability. Gas pockets hiss out when opened.")
const TIER_NAMES := ["Shallow seam", "Rich seam", "Ancient deposit"]
const TOOL_INFO := {
	"pick": "Pick: chips 1 layer off one cell. Slow but safe.",
	"hammer": "Hammer: wide blow, centre goes 2 deep. Can smash finds!",
	"scan": "Detector: scan a patch. Green = treasure, yellow X = gas pocket.",
	"dynamite": "Dynamite: blows a 3x3 hole. Damages anything buried there.",
}

var tier: int = 1
var depth: int = 0
var special: String = ""
var site_trait: String = ""
var bonus_cash: int = 0   # reward for clearing the wall, paid on leaving
var was_cleared: bool = false
var was_flawless: bool = false
var prop_button: Button
var wall
var stability_bar: ProgressBar
var stability_label: Label
var tool_buttons: Dictionary = {}
var info_label: Label
var found_box: VBoxContainer
var message_label: Label
var leave_button: Button
var haul_label: Label
var lucky_total: int = 0     # loose coins knocked out of this wall
var _results_open: bool = false
var _skip_tally: bool = false
var canary = null
var _chirp_timer: float = 0.0


func setup(site_tier: int, site_depth: int = 0, site_special: String = "", trait_id: String = "") -> void:
	tier = clampi(site_tier, 1, 3)
	depth = site_depth
	special = site_special
	site_trait = trait_id if Game.TRAITS.has(trait_id) else ""


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var bg := ColorRect.new()
	bg.color = Color(0.09, 0.07, 0.08)
	bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(bg)

	var title := Label.new()
	if special == "heart":
		title.text = "Something warm pulses behind this rock... dig gently."
		title.add_theme_color_override("font_color", Color(1.0, 0.55, 0.4))
	else:
		title.text = "%s  -  chip carefully, the wall won't hold forever" % TIER_NAMES[tier - 1]
		if site_trait != "":
			var t: Dictionary = Game.TRAITS[site_trait]
			title.text = "%s, %s: %s" % [TIER_NAMES[tier - 1], str(t["name"]).to_lower(), t["desc"]]
	title.position = Vector2(24, 16)
	title.add_theme_font_size_override("font_size", Settings.title_size())
	if special != "heart":
		title.add_theme_color_override("font_color", UiTheme.GOLD)
	add_child(title)

	wall = WallScript.new()
	wall.position = Vector2(24, 52)
	wall.scale = Vector2(WALL_SCALE, WALL_SCALE)
	add_child(wall)
	wall.generate(tier, depth, special, site_trait)
	wall.changed.connect(_refresh)
	wall.treasure_found.connect(_on_found)
	wall.treasure_damaged.connect(_on_damaged)
	wall.collapsed.connect(_on_collapsed)
	wall.cleared.connect(_on_cleared)
	wall.notice.connect(_say)
	wall.treasure_glimpsed.connect(_on_glimpsed)
	wall.lucky_coins.connect(_on_lucky)

	var message_panel := PanelContainer.new()
	message_panel.add_theme_stylebox_override("panel", UiTheme.hud_box())
	message_panel.position = Vector2(24, 460)
	message_panel.size = Vector2(572, 60)
	add_child(message_panel)
	message_label = Label.new()
	message_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	message_label.custom_minimum_size = Vector2(548, 0)
	message_label.text = "Uncover a treasure completely to claim it."
	message_panel.add_child(message_label)

	var side_panel := PanelContainer.new()
	side_panel.position = Vector2(616, 52)
	side_panel.size = Vector2(320, 468)
	add_child(side_panel)
	var side := VBoxContainer.new()
	side.add_theme_constant_override("separation", 6)
	side_panel.add_child(side)

	stability_label = Label.new()
	side.add_child(stability_label)
	stability_bar = ProgressBar.new()
	stability_bar.show_percentage = false
	stability_bar.custom_minimum_size = Vector2(0, 14)
	stability_bar.max_value = wall.stability_max
	side.add_child(stability_bar)

	var tools := GridContainer.new()
	tools.columns = 2
	tools.add_theme_constant_override("h_separation", 6)
	tools.add_theme_constant_override("v_separation", 6)
	side.add_child(tools)
	var group := ButtonGroup.new()
	for id in ["pick", "hammer", "scan"]:
		var b := Button.new()
		b.toggle_mode = true
		b.button_group = group
		b.focus_mode = Control.FOCUS_NONE
		b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		b.pressed.connect(_select_tool.bind(id))
		b.icon = Game.icon({"pick": "pick", "hammer": "hammer", "scan": "detector"}[id])
		tools.add_child(b)
		tool_buttons[id] = b

	var extras := tools
	prop_button = Button.new()
	prop_button.focus_mode = Control.FOCUS_NONE
	prop_button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	prop_button.pressed.connect(wall.shore_up)
	prop_button.icon = Game.icon("prop")
	extras.add_child(prop_button)
	var boom := Button.new()
	boom.toggle_mode = true
	boom.button_group = group
	boom.focus_mode = Control.FOCUS_NONE
	boom.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	boom.pressed.connect(_select_tool.bind("dynamite"))
	boom.icon = Game.icon("dynamite")
	extras.add_child(boom)
	tool_buttons["dynamite"] = boom

	info_label = Label.new()
	info_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	info_label.custom_minimum_size = Vector2(290, 50)
	info_label.add_theme_color_override("font_color", UiTheme.TEXT_DIM)
	side.add_child(info_label)

	haul_label = Label.new()
	haul_label.add_theme_color_override("font_color", UiTheme.GOLD)
	haul_label.add_theme_font_size_override("font_size", Settings.title_size())
	side.add_child(haul_label)

	var found_title := Label.new()
	found_title.text = "Claimed"
	found_title.add_theme_color_override("font_color", UiTheme.GOLD)
	side.add_child(found_title)
	var found_scroll := ScrollContainer.new()
	found_scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	side.add_child(found_scroll)
	found_box = VBoxContainer.new()
	found_box.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	found_box.add_theme_constant_override("separation", 3)
	found_scroll.add_child(found_box)

	leave_button = Button.new()
	leave_button.text = "Pack up and leave"
	leave_button.focus_mode = Control.FOCUS_NONE
	leave_button.pressed.connect(_leave)
	side.add_child(leave_button)

	if Game.level("canary") >= 2:
		canary = CanaryScript.new()
		canary.position = Vector2(892, 4)
		canary.scale = Vector2(2, 2)
		add_child(canary)

	_select_tool("pick")
	_refresh()

	# First dig ever: explain how it works.
	if Game.stat("digs") == 0:
		var guide = PopupScript.new()
		guide.title_text = "How to dig"
		guide.body_text = GUIDE
		guide.button_text = "Got it"
		add_child(guide)


func _process(delta: float) -> void:
	if canary == null:
		return
	canary.nervous = wall.active and wall.gas_near(wall._hover)
	if canary.nervous:
		_chirp_timer -= delta
		if _chirp_timer <= 0.0:
			_chirp_timer = 0.7
			Sfx.play("chirp", randf_range(0.95, 1.1), -12.0)
	else:
		_chirp_timer = 0.0


func _float(at: Vector2, text: String, color: Color) -> void:
	var f = FloatScript.new()
	f.text = text
	f.color = color
	f.position = at
	add_child(f)


func _treasure_center(t: Dictionary) -> Vector2:
	return wall.position + (Vector2(t["x"], t["y"]) + Vector2(t["w"], t["h"]) * 0.5) * WallScript.CELL * WALL_SCALE


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_1:
				_select_tool("pick")
			KEY_2:
				_select_tool("hammer")
			KEY_3:
				_select_tool("scan")
			KEY_4:
				wall.shore_up()
			KEY_5:
				_select_tool("dynamite")


func _select_tool(id: String) -> void:
	wall.tool_name = id
	tool_buttons[id].button_pressed = true
	info_label.text = TOOL_INFO[id]
	wall.queue_redraw()


func _refresh() -> void:
	haul_label.text = "Haul so far: $%d" % _haul_value()
	stability_bar.value = wall.stability
	stability_label.text = "Wall stability: %d / %d" % [int(ceil(wall.stability)), int(wall.stability_max)]
	if wall.focus > 0:
		stability_label.text += "\nSteady hands x%d: strikes -%d%%" %[wall.focus, int(round(wall.focus * WallScript.FOCUS_STEP * 100.0))]
	var ratio: float = wall.stability / wall.stability_max
	stability_bar.modulate = Color(1, 1, 1) if ratio > 0.35 else Color(1.0, 0.45, 0.4)
	tool_buttons["pick"].text = "[1] Pick"
	tool_buttons["hammer"].text = "[2] Hammer"
	tool_buttons["scan"].text = "[3] Scan (%d)" % wall.scans_left
	prop_button.text = "[4] Prop (%d)" % Game.supply_count("prop")
	prop_button.disabled = Game.supply_count("prop") <= 0 or not wall.active
	tool_buttons["dynamite"].text = "[5] Dynamite (%d)" % Game.supply_count("dynamite")
	tool_buttons["dynamite"].disabled = Game.supply_count("dynamite") <= 0
	if wall.tool_name == "dynamite" and Game.supply_count("dynamite") <= 0:
		_select_tool("pick")


func _say(text: String) -> void:
	message_label.text = text


func _on_found(t: Dictionary) -> void:
	var r := Game.rarity_of(t)
	var col := Game.rarity_color(r)
	var row := HBoxContainer.new()
	var icon = IconScript.new()
	icon.treasure_id = t["id"]
	icon.shine = t.get("shine", false)
	icon.quirk = t.get("quirk", false)
	icon.custom_minimum_size = Vector2(24, 24)
	row.add_child(icon)
	var label := Label.new()
	label.text = Game.item_label(t)
	label.add_theme_color_override("font_color", col)
	row.add_child(label)
	found_box.add_child(row)

	var value := Game.item_value(t)
	_say("%s! You freed %s." % [Game.rarity_name(r), Game.item_label(t)])
	_float(_treasure_center(t), "+$%d" % value, col)
	if r >= 2:
		_float(_treasure_center(t) + Vector2(0, -22), Game.rarity_name(r) + "!", col)
	Sfx.play("found", 0.9 + 0.08 * r)
	if r >= 2:
		Sfx.play("sparkle", 1.0 + 0.1 * r, -10.0)
	if r >= 4:
		Sfx.play("fanfare", 1.1)
	if t.get("quirk", false):
		# A rare oddity: make a fuss.
		var first: bool = not Game.quirks_found.has(t["id"])
		_float(_treasure_center(t) + Vector2(0, -44), "Oddity!", Color(1.0, 0.55, 0.95))
		Sfx.play("fanfare", 1.3)
		_say("A rare oddity: the %s!%s" % [Game.QUIRKS[t["id"]], " A new one for your cabinet." if first else ""])
	_hitstop(0.05 + 0.03 * r)
	_refresh()


func _on_glimpsed(t: Dictionary) -> void:
	var r := Game.rarity_of(t)
	Sfx.play("sparkle", 0.8 + 0.12 * r, -16.0 + 2.0 * r)
	if r >= 2:
		_float(_treasure_center(t), Game.rarity_name(r) + "?", Game.rarity_color(r))
		_say("Something %s glints in the rock..." % Game.rarity_name(r).to_lower())


func _on_lucky(amount: int, at: Vector2) -> void:
	Game.money += amount
	Game.changed.emit()
	lucky_total += amount
	Sfx.play("coin", 1.25)
	_float(wall.position + at * WALL_SCALE, "+$%d" % amount, UiTheme.GOLD)
	_refresh()


## A tiny freeze-frame that makes big moments land.
func _hitstop(seconds: float) -> void:
	Engine.time_scale = 0.05
	await get_tree().create_timer(seconds, true, false, true).timeout
	Engine.time_scale = 1.0


func _haul_value() -> int:
	var total := lucky_total
	for t in wall.treasures:
		if t["found"]:
			total += Game.item_value(t)
	return total


func _on_damaged(t: Dictionary) -> void:
	_float(_treasure_center(t), str(Game.CONDITIONS[t["cond"]]["name"]) + "!", Color(1.0, 0.4, 0.35))
	_say("Careful! You damaged something - it is now %s." % str(Game.CONDITIONS[t["cond"]]["name"]).to_lower())


func _on_collapsed() -> void:
	_say("The wall collapsed! You keep only what you fully uncovered.")
	leave_button.text = "Climb out"


func _on_cleared() -> void:
	var flawless := true
	for t in wall.treasures:
		if int(t["cond"]) > 0:
			flawless = false
	was_cleared = true
	was_flawless = flawless
	bonus_cash = 20 * (tier + depth) * (2 if flawless else 1) * (2 if site_trait == "granite" else 1)
	if flawless:
		_say("Flawless dig! Everything recovered in pristine condition. Bonus $%d." % bonus_cash)
	else:
		_say("Wall cleared - you found everything buried here! Bonus $%d." % bonus_cash)
	Sfx.play("fanfare")
	leave_button.text = "Collect and leave"


func _leave() -> void:
	if _results_open:
		return
	_results_open = true
	leave_button.disabled = true
	wall.active = false
	await _show_tally()
	finished.emit(wall.found_items())


## Counts up everything this wall gave you, one line at a time.
func _show_tally() -> void:
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(dim)
	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(480, 0)
	panel.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	panel.grow_horizontal = Control.GROW_DIRECTION_BOTH
	panel.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(panel)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 8)
	panel.add_child(box)
	var title := Label.new()
	title.text = "Your haul"
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title.add_theme_color_override("font_color", UiTheme.GOLD)
	title.add_theme_font_size_override("font_size", Settings.title_size())
	box.add_child(title)
	var list := VBoxContainer.new()
	list.add_theme_constant_override("separation", 4)
	box.add_child(list)
	var total_label := Label.new()
	total_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	total_label.add_theme_color_override("font_color", UiTheme.GOLD)
	total_label.add_theme_font_size_override("font_size", Settings.title_size() + 4)
	box.add_child(total_label)
	var note := Label.new()
	note.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	box.add_child(note)
	var button := Button.new()
	button.text = "Skip"
	button.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	button.custom_minimum_size = Vector2(160, 0)
	button.pressed.connect(func(): _skip_tally = true)
	box.add_child(button)
	button.grab_focus()

	# [label, value, colour, treasure (or {})]
	var entries: Array = []
	for t in wall.treasures:
		if t["found"]:
			entries.append([Game.item_label(t), Game.item_value(t), Game.rarity_color(Game.rarity_of(t)), t])
	if lucky_total > 0:
		entries.append(["Loose coins", lucky_total, UiTheme.GOLD, {}])
	if bonus_cash > 0:
		entries.append(["Flawless bonus" if was_flawless else "Clear bonus", bonus_cash, UiTheme.GOOD, {}])

	var total := 0
	total_label.text = "Total: $0"
	if entries.is_empty():
		var none := Label.new()
		none.text = "Nothing this time. The rock wins today."
		none.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		none.add_theme_color_override("font_color", UiTheme.TEXT_DIM)
		list.add_child(none)
	for i in entries.size():
		var e: Array = entries[i]
		if not _skip_tally:
			await get_tree().create_timer(0.3).timeout
		var row := HBoxContainer.new()
		var t: Dictionary = e[3]
		if not t.is_empty():
			var icon = IconScript.new()
			icon.treasure_id = t["id"]
			icon.shine = t.get("shine", false)
			icon.quirk = t.get("quirk", false)
			icon.custom_minimum_size = Vector2(28, 28)
			row.add_child(icon)
		var name_label := Label.new()
		name_label.text = str(e[0])
		name_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		name_label.add_theme_color_override("font_color", e[2])
		row.add_child(name_label)
		var value_label := Label.new()
		value_label.text = "$%d" % int(e[1])
		value_label.add_theme_color_override("font_color", e[2])
		row.add_child(value_label)
		list.add_child(row)
		total += int(e[1])
		total_label.text = "Total: $%d" % total
		if not _skip_tally:
			Sfx.play("coin", 0.85 + 0.06 * i)

	if total > 0 and total > Game.stat("best_haul"):
		note.text = "New best haul!"
		note.add_theme_color_override("font_color", UiTheme.GOOD)
		Sfx.play("fanfare", 1.15)
		Game.stat_max("best_haul", total)
	button.text = "Continue"
	button.grab_focus()
	await button.pressed
