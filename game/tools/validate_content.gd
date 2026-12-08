extends SceneTree
## validate_content.gd — kiểm tra dữ liệu content/*.json lúc CI (design/04-gameplay-data-driven.md §7).
## Chạy:  godot --headless --path game -s res://tools/validate_content.gd
## Exit 0 = hợp lệ · Exit 1 = có lỗi (id trùng, tham chiếu hỏng, schema sai).

var errors := 0

func _initialize() -> void:
	var realms := _load("res://content/realms.json", ["id", "name", "tiers", "tu_vi_per_tier", "tho_nguyen"])
	var items := _load("res://content/items.json", ["id", "name", "type", "rank", "stack"])
	var techniques := _load("res://content/techniques.json", ["id", "name", "grade", "element", "tiers", "learn"])
	var loot := _load("res://content/loot_tables.json", ["id", "rolls", "entries"])
	var characters := _load("res://content/characters.json", ["id", "display_name", "gender", "linh_can", "realm", "base_stats"])
	var quests := _load("res://content/quests.json", ["id", "name", "desc", "type", "reward"])
	var enemies := _load("res://content/enemies.json", ["id", "name", "hp", "speed", "loot_table"])
	var recipes := _load("res://content/recipes.json", ["id", "name", "desc", "inputs", "outputs"])
	var achievements := _load("res://content/achievements.json", ["id", "name", "desc", "type", "reward"])

	for aid in achievements:
		var a: Dictionary = achievements[aid]
		match str(a.get("type", "")):
			"kill":
				if str(a.get("enemy", "")) != "" and str(a.get("enemy", "")) != "*":
					_ref(enemies, str(a.get("enemy", "")), "enemy", "achievements/%s.enemy" % aid)
			"collect":
				_ref(items, str(a.get("item", "")), "item", "achievements/%s.item" % aid)
			"realm":
				_ref(realms, str(a.get("realm", "")), "realm", "achievements/%s.realm" % aid)
			"flag":
				pass
			"quests":
				pass
			_:
				_err("achievements/%s: type không hợp lệ '%s'" % [aid, str(a.get("type", ""))])

	for iid in items:
		var it2: Dictionary = items[iid]
		for e in it2.get("effects", []):
			if not e.has("stat") or not e.has("value"):
				_err("items/%s: effect thiếu stat/value" % iid)

	for rid in recipes:
		var r: Dictionary = recipes[rid]
		for it in r.get("inputs", []):
			_ref(items, str(it.get("id", "")), "item", "recipes/%s.inputs" % rid)
			if int(it.get("count", 0)) <= 0:
				_err("recipes/%s: input count phải > 0" % rid)
		for o in r.get("outputs", []):
			_ref(items, str(o.get("id", "")), "item", "recipes/%s.outputs" % rid)

	for eid in enemies:
		var e: Dictionary = enemies[eid]
		_ref(loot, str(e.get("loot_table", "")), "loot_table", "enemies/%s.loot_table" % eid)
		if int(e.get("hp", 0)) <= 0:
			_err("enemies/%s: hp phải > 0" % eid)

	for qid in quests:
		var q: Dictionary = quests[qid]
		match str(q.get("type", "")):
			"collect":
				_ref(items, str(q.get("item", "")), "item", "quests/%s.item" % qid)
				if int(q.get("count", 0)) <= 0:
					_err("quests/%s: count phải > 0" % qid)
			"realm":
				_ref(realms, str(q.get("realm", "")), "realm", "quests/%s.realm" % qid)
			"flag":
				if str(q.get("flag", "")) == "":
					_err("quests/%s: thiếu flag" % qid)
			"kill":
				if str(q.get("enemy", "")) != "":
					_ref(enemies, str(q.get("enemy", "")), "enemy", "quests/%s.enemy" % qid)
				if int(q.get("count", 0)) <= 0:
					_err("quests/%s: count phải > 0" % qid)
			_:
				_err("quests/%s: type không hợp lệ '%s'" % [qid, str(q.get("type", ""))])
		for it in q.get("reward", {}).get("items", []):
			_ref(items, str(it.get("id", "")), "item", "quests/%s.reward" % qid)

	# --- Tham chiếu chéo ---
	for cid in characters:
		var c: Dictionary = characters[cid]
		_ref(realms, str(c.get("realm", {}).get("id", "")), "realm", "characters/%s.realm" % cid)
		_ref(techniques, str(c.get("technique", "")), "technique", "characters/%s.technique" % cid)
		for it in c.get("start_items", []):
			_ref(items, str(it), "item", "characters/%s.start_items" % cid)
	for tid in techniques:
		var t: Dictionary = techniques[tid]
		_ref(realms, str(t.get("learn", {}).get("realm", "")), "realm", "techniques/%s.learn.realm" % tid)
		for p in t.get("passives", []):
			if not p.has("stat") or not p.has("per_tier"):
				_err("techniques/%s: passive thiếu stat/per_tier" % tid)
	for lid in loot:
		var l: Dictionary = loot[lid]
		var rolls = l.get("rolls", [1, 1])
		if rolls.size() == 2 and int(rolls[0]) > int(rolls[1]):
			_err("loot_tables/%s: rolls[0] > rolls[1]" % lid)
		for e in l.get("entries", []):
			_ref(items, str(e.get("item", "")), "item", "loot_tables/%s.entries" % lid)
			if int(e.get("weight", 0)) <= 0:
				_err("loot_tables/%s: weight phải > 0 (item %s)" % [lid, str(e.get("item", ""))])
	for rid in realms:
		var r: Dictionary = realms[rid]
		for it in r.get("breakthrough", {}).get("items", []):
			_ref(items, str(it.get("id", "")), "item", "realms/%s.breakthrough" % rid)

	if errors == 0:
		print("✅ Content hợp lệ: %d realms, %d items, %d techniques, %d loot, %d characters, %d quests, %d enemies, %d recipes, %d achievements" %
			[realms.size(), items.size(), techniques.size(), loot.size(), characters.size(), quests.size(), enemies.size(), recipes.size(), achievements.size()])
		quit(0)
	else:
		print("❌ Có %d lỗi dữ liệu — xem log trên." % errors)
		quit(1)

func _load(path: String, required: Array) -> Dictionary:
	var table := {}
	var text := FileAccess.get_file_as_string(path)
	if text.is_empty():
		_err("Không đọc được: %s" % path)
		return table
	var data = JSON.parse_string(text)
	if typeof(data) != TYPE_DICTIONARY:
		_err("JSON không phải object: %s" % path)
		return table
	if int(data.get("schema", 0)) != 1:
		_err("schema phải = 1: %s" % path)
	for key in data.keys():
		if key == "schema":
			continue
		for row in data[key]:
			if typeof(row) != TYPE_DICTIONARY or not row.has("id"):
				_err("Dòng thiếu id trong %s" % path)
				continue
			for field in required:
				if not row.has(field):
					_err("%s/%s: thiếu trường '%s'" % [path.get_file(), str(row["id"]), field])
			if table.has(row["id"]):
				_err("Id trùng '%s' trong %s" % [str(row["id"]), path])
			table[row["id"]] = row
	return table

func _ref(table: Dictionary, id: String, kind: String, where: String) -> void:
	if id == "" or not table.has(id):
		_err("%s: %s id không tồn tại '%s'" % [where, kind, id])

func _err(msg: String) -> void:
	errors += 1
	printerr("  ✗ " + msg)
