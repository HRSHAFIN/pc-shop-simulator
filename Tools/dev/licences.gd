# Writes the licence texts of the engine and of everything inside it. Used by licences.py.
extends SceneTree

func _init() -> void:
	var out := FileAccess.open(OS.get_cmdline_user_args()[0], FileAccess.WRITE)
	out.store_string(Engine.get_license_text().strip_edges() + "\n\n\nParts of other people inside the engine\n\n")
	for part in Engine.get_copyright_info():
		out.store_string(part.name + "\n")
		for p in part.parts:
			for c in p.copyright:
				out.store_string("    (c) " + c + "\n")
			out.store_string("    Licence: " + p.license + "\n")
	out.store_string("\n\nThe licences named above\n")
	var texts := Engine.get_license_info()
	for id in texts:
		out.store_string("\n---- " + id + " ----\n\n" + str(texts[id]).strip_edges() + "\n")
	out.close()
	quit()
