extends SceneTree

func _initialize():
    call_deferred("exercise")

func exercise():
    var scene = load("res://Bassin.tscn").instantiate()
    root.add_child(scene)
    await process_frame
    for code in [KEY_ENTER, KEY_SPACE, KEY_R, KEY_TAB, KEY_M, KEY_T, KEY_I, KEY_RIGHT, KEY_T, KEY_B, KEY_I, KEY_I, KEY_B, KEY_RIGHT, KEY_B, KEY_E, KEY_RIGHT, KEY_E, KEY_G, KEY_G, KEY_L, KEY_L, KEY_O, KEY_V, KEY_J, KEY_V, KEY_V, KEY_V, KEY_H, KEY_H, KEY_P, KEY_P]:
        var event = InputEventKey.new()
        event.keycode = code
        event.pressed = true
        scene._input(event)
        await process_frame
    var click = InputEventMouseButton.new()
    click.button_index = MOUSE_BUTTON_LEFT
    click.pressed = true
    scene._input(click)
    await process_frame
    print("Scene and input smoke test complete")
    quit()
