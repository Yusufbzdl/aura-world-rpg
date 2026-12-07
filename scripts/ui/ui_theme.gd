class_name UIThemeHelper
extends RefCounted
## V2.0 Arayüz Stili: Koyu obsidyen-lacivert paneller, gök mavisi/altın çerçeveler ve net yuva kutuları.


static func apply_modal_theme(root: Control) -> void:
	if root == null:
		return
	root.mouse_filter = Control.MOUSE_FILTER_STOP
	var dimmer := root.get_node_or_null("Dimmer") as Control
	if dimmer:
		dimmer.mouse_filter = Control.MOUSE_FILTER_STOP

	var panel := root.get_node_or_null("Center/Panel") as PanelContainer
	if panel == null:
		panel = root.get_node_or_null("CenterContainer/PanelContainer") as PanelContainer
	if panel:
		panel.mouse_filter = Control.MOUSE_FILTER_STOP
		var box := StyleBoxFlat.new()
		box.bg_color = Color(0.05, 0.08, 0.15, 0.96)
		box.border_color = Color(0.22, 0.74, 0.97, 0.85)
		box.set_border_width_all(2)
		box.set_corner_radius_all(10)
		box.set_content_margin_all(8)
		panel.add_theme_stylebox_override("panel", box)

	_style_sub_panels_and_buttons(root)


static func _style_sub_panels_and_buttons(node: Node) -> void:
	if node is Container and not (node is PanelContainer):
		(node as Control).mouse_filter = Control.MOUSE_FILTER_PASS
	if node is PanelContainer and node.name != "Panel" and node.name != "PanelContainer":
		(node as Control).mouse_filter = Control.MOUSE_FILTER_STOP
		var sub := StyleBoxFlat.new()
		sub.bg_color = Color(0.08, 0.12, 0.22, 0.92)
		sub.border_color = Color(0.28, 0.42, 0.65, 0.65)
		sub.set_border_width_all(1)
		sub.set_corner_radius_all(6)
		sub.set_content_margin_all(10)
		(node as PanelContainer).add_theme_stylebox_override("panel", sub)
	elif node is Button:
		var btn := node as Button
		if not (btn is OptionButton) and not (btn is CheckButton):
			btn.focus_mode = Control.FOCUS_NONE
		var normal := StyleBoxFlat.new()
		normal.bg_color = Color(0.11, 0.17, 0.30, 0.95)
		normal.border_color = Color(0.25, 0.55, 0.85, 0.75)
		normal.set_border_width_all(1)
		normal.set_corner_radius_all(6)
		normal.set_content_margin_all(8)

		var hover := normal.duplicate()
		hover.bg_color = Color(0.16, 0.25, 0.44, 1.0)
		hover.border_color = Color(0.96, 0.62, 0.04, 0.95)

		var pressed := normal.duplicate()
		pressed.bg_color = Color(0.08, 0.14, 0.26, 1.0)
		pressed.border_color = Color(0.22, 0.74, 0.97, 1.0)

		var disabled := normal.duplicate()
		disabled.bg_color = Color(0.07, 0.10, 0.17, 0.65)
		disabled.border_color = Color(0.20, 0.25, 0.35, 0.4)

		btn.add_theme_stylebox_override("normal", normal)
		btn.add_theme_stylebox_override("hover", hover)
		btn.add_theme_stylebox_override("pressed", pressed)
		btn.add_theme_stylebox_override("disabled", disabled)

	for child in node.get_children():
		_style_sub_panels_and_buttons(child)
