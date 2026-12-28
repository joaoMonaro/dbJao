extends SceneTree

# Examine one standing pose. Keep the full alpha bounds for validation even
# when a faint halo makes the apparent height smaller.
func measure(label: String, frame: Image, factor: Vector2, origin_y: float) -> Rect2i:
    var box := frame.get_used_rect()
    var partial := 0
    var solid := Rect2i()
    for y in range(box.position.y, box.end.y):
        for x in range(box.position.x, box.end.x):
            var alpha := frame.get_pixel(x, y).a8
            if alpha > 0 and alpha < 255:
                partial += 1
            if alpha >= 128:
                var pixel := Rect2i(x, y, 1, 1)
                solid = solid.merge(pixel) if solid.has_area() else pixel
    var feet := origin_y + (box.end.y - 1 - frame.get_height() / 2.0) * factor.y
    print(label, " • canvas ", frame.get_size(), " • área ", box, " • escala ", factor,
        " • altura no mapa ", snappedf(box.size.y * factor.y, 0.1),
        " • pés ", snappedf(feet, 0.1), " • alpha parcial ", partial)
    if partial > 0:
        print("  Núcleo ≥ 50%: ", solid, " • altura no mapa ", snappedf(solid.size.y * factor.y, 0.1))
    return box if partial == 0 else Rect2i()


func audit_island() -> void:
    var hero = load("res://scenes/Player.tscn").instantiate()
    var sprite = hero.get_node("VisualRoot/AnimatedSprite2D")
    var idle = sprite.sprite_frames.get_frame_texture("idle", 0)
    measure("Goku", idle.get_image(), sprite.scale, sprite.position.y)
    hero.free()
    for npc in ["Bulma", "MasterKame"]:
        var scene = load("res://scenes/%s.tscn" % npc).instantiate()
        var body = scene.get_node("Sprite")
        var frame = body.texture.get_image()
        if frame.is_compressed():
            frame.decompress()
        if body.region_enabled:
            frame = frame.get_region(Rect2i(body.region_rect))
        measure(npc, frame, body.scale, body.position.y)
        scene.free()


func check_pose(path: String, size: String, height: int) -> bool:
    var frame := Image.load_from_file(ProjectSettings.globalize_path(path))
    if frame == null or frame.is_empty():
        return false
    var box := measure(path, frame, Vector2.ONE, 0)
    var canvas := 256 if size == "grande" else 192
    var feet := canvas - 33
    var valid := true
    if frame.get_size() != Vector2i(canvas, canvas):
        print("Canvas esperado: ", canvas, "×", canvas)
        valid = false
    if not box.has_area():
        print("Quadro vazio ou com alpha parcial.")
        return false
    if box.position.x == 0 or box.position.y == 0 or box.end.x == frame.get_width() or box.end.y == frame.get_height():
        print("Silhueta encostada na borda. Confira o recorte.")
        valid = false
    if box.end.y - 1 != feet:
        print("Apoio esperado em y = ", feet)
        valid = false
    if height != box.size.y or (size == "ilha" and (height < 121 or height > 128)):
        print("Confira a altura solicitada (", height, " px) e a faixa do porte.")
        valid = false
    return valid


func _initialize() -> void:
    var args := OS.get_cmdline_user_args()
    if args.is_empty():
        audit_island()
        quit()
    elif args.size() != 3 or args[1] not in ["pequeno", "normal", "ilha", "grande"] or not args[2].is_valid_int():
        print("Uso: -- caminho.png pequeno|normal|ilha|grande altura_px")
        quit(2)
    else:
        quit(0 if check_pose(args[0], args[1], args[2].to_int()) else 1)
