extends Node3D
## Compact single-player open-world prototype. Built with primitive placeholder art
## so gameplay systems can be tested before importing final assets.

const WALK_SPEED := 7.0
const JUMP_SPEED := 6.0
const GRAVITY := 22.0
const MOUSE_SENS := 0.0025
const CITY_OFFSET := 300.0
const FACTIONS := ["Street Gang", "Police", "FBI", "Army", "Marines", "Navy SEALs"]
const FACTION_COLORS := {
	"Street Gang": Color(0.75, 0.12, 0.12),
	"Police": Color(0.12, 0.3, 0.9),
	"FBI": Color(0.08, 0.08, 0.12),
	"Army": Color(0.32, 0.42, 0.22),
	"Marines": Color(0.55, 0.32, 0.18),
	"Navy SEALs": Color(0.08, 0.22, 0.28),
	"Civilian": Color(0.65, 0.65, 0.7)
}

var player: CharacterBody3D
var camera: Camera3D
var player_visual: MeshInstance3D
var hud: Label
var current_faction := "Civilian"
var current_city := 0
var wanted_level := 0
var gang_heat := 0.0
var gang_betrayal := false
var mission_active := false
var mission_progress := 0
var mission_target := Vector3.ZERO
var game_clock := 0.0
var yaw := 0.0
var pitch := 0.0
var third_person := false
var city_roots: Array[Node3D] = []
var npcs: Array[Dictionary] = []
var recruiters: Array[Dictionary] = []
var mission_marker: MeshInstance3D

func _ready() -> void:
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	_build_environment()
	_build_player()
	_build_city(0, Vector3.ZERO)
	_build_city(1, Vector3(CITY_OFFSET, 0, 0))
	_build_hud()
	_spawn_faction_recruiters()
	_spawn_population()
	_set_camera_mode(false)

func _build_environment() -> void:
	var world := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	sky.sky_material = ProceduralSkyMaterial.new()
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.55
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	world.environment = env
	add_child(world)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -30, 0)
	sun.shadow_enabled = true
	sun.light_energy = 1.1
	add_child(sun)

func _build_player() -> void:
	player = CharacterBody3D.new()
	player.name = "Player"
	player.position = Vector3(0, 1.1, 12)
	var shape := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.38
	capsule.height = 1.8
	shape.shape = capsule
	player.add_child(shape)
	player_visual = MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = 0.38
	mesh.height = 1.8
	player_visual.mesh = mesh
	player_visual.position.y = 0.0
	player.add_child(player_visual)
	camera = Camera3D.new()
	camera.position = Vector3(0, 0.65, 0)
	camera.current = true
	player.add_child(camera)
	add_child(player)

func _build_city(city_id: int, origin: Vector3) -> void:
	var root := Node3D.new()
	root.name = "HarborCity" if city_id == 0 else "DesertCounty"
	root.position = origin
	add_child(root)
	city_roots.append(root)
	var ground := _box(root, Vector3(0, -0.5, 0), Vector3(180, 1, 180), Color(0.22, 0.28, 0.22), true)
	ground.name = "Ground"
	# Main cross streets and smaller side roads.
	_box(root, Vector3(0, 0.015, 0), Vector3(180, 0.03, 15), Color(0.09, 0.1, 0.11), false)
	_box(root, Vector3(0, 0.02, 0), Vector3(15, 0.04, 180), Color(0.09, 0.1, 0.11), false)
	for x in [-65, -35, 35, 65]:
		for z in [-65, -35, 35, 65]:
			var h := randf_range(8.0, 24.0)
			var col := Color.from_hsv(randf_range(0.05, 0.12), 0.15, randf_range(0.35, 0.65))
			_box(root, Vector3(x, h * 0.5, z), Vector3(randf_range(12, 18), h, randf_range(12, 18)), col, true)
	# Civic and military compounds are visually distinct landmarks.
	_box(root, Vector3(-58, 2, 0), Vector3(18, 4, 18), Color(0.16, 0.25, 0.42), true)
	_box(root, Vector3(58, 2, 0), Vector3(22, 4, 22), Color(0.28, 0.34, 0.2), true)
	_box(root, Vector3(0, 1.5, -58), Vector3(18, 3, 18), Color(0.28, 0.28, 0.32), true)
	for i in 12:
		var px := randf_range(-78, 78)
		var pz := randf_range(-78, 78)
		if absf(px) < 12 or absf(pz) < 12:
			continue
		_box(root, Vector3(px, 0.8, pz), Vector3(1.4, 1.6, 1.4), Color(0.15, 0.35, 0.18), false)

func _box(parent: Node3D, pos: Vector3, size: Vector3, color: Color, solid: bool) -> MeshInstance3D:
	var visual := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.88
	box.material = mat
	visual.mesh = box
	visual.position = pos
	parent.add_child(visual)
	if solid:
		var body := StaticBody3D.new()
		body.position = pos
		var cs := CollisionShape3D.new()
		var shape := BoxShape3D.new()
		shape.size = size
		cs.shape = shape
		body.add_child(cs)
		parent.add_child(body)
	return visual

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	hud = Label.new()
	hud.position = Vector2(18, 14)
	hud.add_theme_font_size_override("font_size", 17)
	hud.add_theme_color_override("font_color", Color.WHITE)
	hud.add_theme_color_override("font_outline_color", Color.BLACK)
	hud.add_theme_constant_override("outline_size", 5)
	layer.add_child(hud)
	var help := Label.new()
	help.text = "WASD move  SPACE jump  V camera  E interact  M change city  ESC mouse"
	help.position = Vector2(18, 1000)
	help.add_theme_font_size_override("font_size", 16)
	help.add_theme_color_override("font_color", Color.WHITE)
	help.add_theme_color_override("font_outline_color", Color.BLACK)
	help.add_theme_constant_override("outline_size", 4)
	layer.add_child(help)

func _spawn_faction_recruiters() -> void:
	var locations := [
		["Street Gang", Vector3(-18, 0, 25)],
		["Police", Vector3(-58, 0, 0)],
		["FBI", Vector3(0, 0, -58)],
		["Army", Vector3(58, 0, 0)],
		["Marines", Vector3(58, 0, 12)],
		["Navy SEALs", Vector3(68, 0, 12)]
	]
	for entry in locations:
		var faction: String = entry[0]
		var pos: Vector3 = entry[1]
		var marker := _box(city_roots[0], pos + Vector3(0, 1.1, 0), Vector3(2.2, 2.2, 2.2), FACTION_COLORS[faction], false)
		marker.name = faction.replace(" ", "") + "Recruiter"
		recruiters.append({"faction": faction, "position": pos, "marker": marker})

func _spawn_population() -> void:
	for city_id in 2:
		var base_x := CITY_OFFSET * city_id
		for i in 16:
			var faction := "Civilian"
			if i < 4:
				faction = "Street Gang"
			elif i < 6:
				faction = "Police"
			var pos := Vector3(base_x + randf_range(-72, 72), 1.0, randf_range(-72, 72))
			_spawn_npc(faction, pos, city_id)

func _spawn_npc(faction: String, pos: Vector3, city_id: int) -> void:
	var npc := CharacterBody3D.new()
	npc.name = faction.replace(" ", "") + "NPC"
	var cs := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.35
	capsule.height = 1.7
	cs.shape = capsule
	npc.add_child(cs)
	var visual := MeshInstance3D.new()
	var cm := CapsuleMesh.new()
	cm.radius = 0.35
	cm.height = 1.7
	visual.mesh = cm
	var mat := StandardMaterial3D.new()
	mat.albedo_color = FACTION_COLORS[faction]
	visual.material_override = mat
	npc.add_child(visual)
	npc.position = pos
	city_roots[city_id].add_child(npc)
	npcs.append({"node": npc, "faction": faction, "city": city_id, "home": pos, "wander": pos, "cooldown": randf_range(1, 5)})

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		yaw -= event.relative.x * MOUSE_SENS
		pitch = clampf(pitch - event.relative.y * MOUSE_SENS, -1.45, 1.45)
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.keycode:
			KEY_V:
				_set_camera_mode(not third_person)
			KEY_E:
				_interact()
			KEY_M:
				_change_city()
			KEY_ESCAPE:
				Input.mouse_mode = Input.MOUSE_MODE_VISIBLE if Input.mouse_mode == Input.MOUSE_MODE_CAPTURED else Input.MOUSE_MODE_CAPTURED

func _physics_process(delta: float) -> void:
	game_clock += delta
	player.rotation.y = yaw
	camera.rotation.x = pitch
	var input_dir := Vector3.ZERO
	input_dir.x = Input.get_axis("ui_left", "ui_right")
	input_dir.z = Input.get_axis("ui_up", "ui_down")
	# Also support WASD independently of project input-map defaults.
	input_dir = Vector3(
		float(Input.is_key_pressed(KEY_D)) - float(Input.is_key_pressed(KEY_A)),
		0.0,
		float(Input.is_key_pressed(KEY_S)) - float(Input.is_key_pressed(KEY_W))
	)
	input_dir = input_dir.normalized()
	var direction := player.global_transform.basis * input_dir
	player.velocity.x = direction.x * WALK_SPEED
	player.velocity.z = direction.z * WALK_SPEED
	if player.is_on_floor():
		if Input.is_key_pressed(KEY_SPACE):
			player.velocity.y = JUMP_SPEED
		else:
			player.velocity.y = -0.2
	else:
		player.velocity.y -= GRAVITY * delta
	player.move_and_slide()
	_update_npcs(delta)
	_update_gang_heat(delta)
	if mission_active and player.global_position.distance_to(mission_target) < 4.0:
		mission_progress += 1
		mission_active = false
		wanted_level = maxi(0, wanted_level - 1)
	_update_hud()

func _update_npcs(delta: float) -> void:
	for data in npcs:
		var npc: CharacterBody3D = data.node
		if not is_instance_valid(npc):
			continue
		if int(data.city) != current_city:
			continue
		var faction: String = data.faction
		var target := Vector3.ZERO
		var hostile := false
		if faction == "Street Gang" and gang_betrayal and gang_heat > 0.05:
			var distance_to_player := npc.global_position.distance_to(player.global_position)
			# Full pursuit in the old city; in the new city they only become
			# aggressive during close-range drive-by encounters.
			if current_city == 0 or distance_to_player < 18.0:
				target = player.global_position
				hostile = true
		elif faction == "Police" and wanted_level > 0:
			target = player.global_position
			hostile = true
		var pursuit_range := 65.0 if faction == "Police" or current_city == 0 else 18.0
		if hostile and npc.global_position.distance_to(target) < pursuit_range:
			var toward := (target - npc.global_position).normalized()
			var pursuit_speed := 5.0 if faction == "Police" else (4.0 if current_city == 0 else 2.8)
			npc.velocity.x = toward.x * pursuit_speed
			npc.velocity.z = toward.z * pursuit_speed
		else:
			data.cooldown = float(data.cooldown) - delta
			if float(data.cooldown) <= 0.0:
				data.wander = data.home + Vector3(randf_range(-12, 12), 0, randf_range(-12, 12))
				data.cooldown = randf_range(3, 8)
			var toward := data.wander - npc.global_position
			if toward.length() > 1.0:
				npc.velocity.x = toward.normalized().x * 1.5
				npc.velocity.z = toward.normalized().z * 1.5
			else:
				npc.velocity.x = move_toward(npc.velocity.x, 0.0, 3.0 * delta)
				npc.velocity.z = move_toward(npc.velocity.z, 0.0, 3.0 * delta)
		npc.velocity.y -= GRAVITY * delta
		npc.move_and_slide()

func _update_gang_heat(delta: float) -> void:
	if gang_betrayal and current_city == 0:
		gang_heat = maxf(0.0, gang_heat - delta / 240.0)
	elif gang_betrayal and current_city == 1:
		gang_heat = maxf(0.0, gang_heat - delta / 90.0)

func _interact() -> void:
	var nearest := ""
	var nearest_dist := 8.0
	for entry in recruiters:
		var pos: Vector3 = entry.position
		var d := player.global_position.distance_to(pos)
		if d < nearest_dist:
			nearest_dist = d
			nearest = entry.faction
	if nearest != "":
		if current_faction == nearest:
			_leave_faction()
		elif current_faction == "Civilian":
			current_faction = nearest
			player_visual.material_override = _material(FACTION_COLORS[current_faction])
		else:
			_notify("You must leave your current faction before joining another.")
		return
	if not mission_active:
		mission_active = true
		var base := CITY_OFFSET * current_city
		mission_target = Vector3(base + 35, 0, 35)
		mission_marker = _box(city_roots[current_city], mission_target + Vector3(0, 1.5, 0), Vector3(2, 3, 2), Color.GOLD, false)
		_notify("Mission started: reach the gold marker.")
	else:
		_notify("Mission already active. Reach the gold marker.")

func _leave_faction() -> void:
	if current_faction == "Street Gang":
		gang_betrayal = true
		gang_heat = 1.0
	current_faction = "Civilian"
	player_visual.material_override = _material(FACTION_COLORS["Civilian"])
	_notify("You left the faction. Your former gang remembers the betrayal.")

func _change_city() -> void:
	current_city = 1 - current_city
	player.global_position = Vector3(CITY_OFFSET * current_city, 1.2, 12)
	player.velocity = Vector3.ZERO
	yaw = 0.0
	_notify("You moved to " + ("Desert County. Gang threat reduced, but drive-bys remain possible." if current_city == 1 else "Harbor City. Old gang territory is dangerous again."))

func _set_camera_mode(is_third: bool) -> void:
	third_person = is_third
	camera.position = Vector3(0, 1.4, 4.5) if third_person else Vector3(0, 0.65, 0)
	camera.fov = 75.0 if third_person else 85.0
	player_visual.visible = third_person

func _material(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	return mat

func _notify(message: String) -> void:
	if hud:
		hud.text = message + "\n" + hud.text

func _update_hud() -> void:
	var city_name := "Harbor City" if current_city == 0 else "Desert County"
	var camera_name := "THIRD PERSON" if third_person else "FIRST PERSON"
	var heat_text := "Gang threat: " + str(roundi(gang_heat * 100.0)) + "%" if gang_betrayal else "Gang threat: none"
	var mission_text := "Mission: active — reach gold marker" if mission_active else "Mission: none (E near a base to start)"
	hud.text = "%s | %s | %s\nFaction: %s | Wanted: %d | %s\n%s\nWASD move • SPACE jump • V camera • E interact • M change city" % [city_name, camera_name, Time.get_time_string_from_system(), current_faction, wanted_level, heat_text, mission_text]
