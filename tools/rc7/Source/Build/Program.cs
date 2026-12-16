using Mono.Cecil;
using Mono.Cecil.Cil;
var dst=args[0]; Directory.CreateDirectory(dst);
using var mod=ModuleDefinition.ReadModule("ref/Uzay.dll");
using var next=ModuleDefinition.ReadModule("Hooks/bin/Release/net8.0/SpaceNext.dll");
MethodReference H(string name)=>mod.ImportReference(next.GetType("SpaceNext.Hooks").Methods.Single(x=>x.Name==name));
TypeDefinition T(string name)=>mod.GetType("Uzay.Game."+name)??mod.Types.Single(t=>t.Name==name);
MethodDefinition M(string type,string name,int size=-1)=>T(type).Methods.Single(m=>m.Name==name&&(size<0||m.Parameters.Count==size));
Instruction Self()=>Instruction.Create(OpCodes.Ldarg_0);
Instruction Arg()=>Instruction.Create(OpCodes.Ldarg_1);
Instruction Field(string type,string name)=>Instruction.Create(OpCodes.Ldfld,T(type).Fields.Single(f=>f.Name==name));
Instruction Hook(string name)=>Instruction.Create(OpCodes.Call,H(name));
Instruction Invoke(MethodDefinition m,string name)=>m.Body.Instructions.Single(i=>i.Operand is MethodReference a&&a.Name==name);
void Insert(MethodDefinition m,Instruction target,params Instruction[] code){
 var il=m.Body.GetILProcessor();
 foreach(var c in code)il.InsertBefore(target,c);
}
void Before(MethodDefinition m,string hook,params Instruction[] code){
 Insert(m,m.Body.Instructions.First(),code.Append(Hook(hook)).ToArray());
}
{
    void Redirect(MethodDefinition method, string hook, bool self=true, bool passArgs=true)
    {
        method.Body = new MethodBody(method);
        var il = method.Body.GetILProcessor();
        if (self && method.HasThis) il.Append(Self());
        if(passArgs) foreach (var p in method.Parameters) il.Emit(OpCodes.Ldarg,p);
        il.Append(Hook(hook));il.Emit(OpCodes.Ret);
    }
    var sr=M("ShipView","_Ready");
    foreach(var exit in sr.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray())
        Insert(sr,exit,Self(),Self(),Field("ShipView","_material"),Self(),Field("ShipView","_roomMaterial"),Hook("ShipReady196"));
    Redirect(M("Background","_Draw"),"Sky196");
    var foreground=T("Background").NestedTypes.Single(t=>t.Name=="Foreground").Methods.Single(m=>m.Name=="_Draw");
    foreground.Body=new MethodBody(foreground);
    foreground.Body.GetILProcessor().Emit(OpCodes.Ret);
    Redirect(M("PortraitView","_Draw"),"Portrait196");
    var story=M("StoryPortrait","_Draw");
    story.Body=new MethodBody(story);
    var s=story.Body.GetILProcessor();
    s.Append(Self());s.Append(Self());s.Append(Field("StoryPortrait","_who"));s.Append(Self());s.Append(Field("StoryPortrait","_expr"));
    s.Append(Hook("Story196"));s.Emit(OpCodes.Ret);
    Redirect(M("ShipArt","File"),"LegacyFile196");
    Redirect(M("ShipArt","Get"),"Entry196");
    Redirect(M("ShipArt","Icon"),"Icon196");
    Redirect(M("ShipArt","Tile"),"Tile196");
}
{
    // The simulation and camera loops stay intact. Only the art-producing leaf methods change.
    void WorldLeaf(string source, string hook, bool simulation = false, bool spins = false)
    {
        var method = M("WorldDecor", source);
        var target = H(hook);
        var body = method.Body = new MethodBody(method);
        var il = body.GetILProcessor();
        il.Append(Self());
        foreach (var p in method.Parameters) il.Append(il.Create(OpCodes.Ldarg, p));
        if (simulation) { il.Append(Self()); il.Append(Field("WorldDecor", "_sim")); }
        if (spins) { il.Append(Self()); il.Append(Field("WorldDecor", "_gateSpin")); }
        var parameters = new List<string> { method.DeclaringType.FullName };
        parameters.AddRange(method.Parameters.Select(p => p.ParameterType.FullName));
        if (simulation) parameters.Add(T("WorldDecor").Fields.Single(f => f.Name == "_sim").FieldType.FullName);
        if (spins) parameters.Add(T("WorldDecor").Fields.Single(f => f.Name == "_gateSpin").FieldType.FullName);
        if (!parameters.SequenceEqual(target.Parameters.Select(p => p.ParameterType.FullName)) ||
            method.ReturnType.FullName != target.ReturnType.FullName || !method.HasThis)
            throw new InvalidOperationException("Mismatched WorldDecor hook: " + source);
        il.Append(il.Create(OpCodes.Call, target));
        il.Append(il.Create(OpCodes.Ret));
    }

    WorldLeaf("DrawRealAsteroid", "WorldRock");
    WorldLeaf("DrawGasCloud", "WorldGas", true);
    WorldLeaf("DrawStation", "WorldPort", true);
    WorldLeaf("DrawGate", "WorldGate", true, true);
    WorldLeaf("DrawStarAndPlanets", "WorldCelestials", true);
    WorldLeaf("DrawNebula", "WorldNebula", true);
    WorldLeaf("DrawHazard", "WorldHazard", true);
    WorldLeaf("DrawHulkArt", "WorldHulk");
    WorldLeaf("DrawWreck", "WorldSalvage", true);
    WorldLeaf("DrawBeacon", "WorldRescue", true);
    WorldLeaf("DrawMerchant", "WorldTrader", true);
    WorldLeaf("DrawCastaways", "WorldPods", true);
    WorldLeaf("DrawDerelicts", "WorldAbandoned", true);
    WorldLeaf("DrawAnomalies", "WorldRifts", true);
    WorldLeaf("DrawUniques", "WorldUnique", true);
    WorldLeaf("DrawMegaBack", "WorldMega", true);
    WorldLeaf("Glyphs", "WorldInscription");
    WorldLeaf("DrawRuin", "WorldRuin");
    WorldLeaf("DrawSilentGate", "WorldSilentGate");
    WorldLeaf("DrawAshTrace", "WorldAsh");

    // Discard the old solid-white procedural star surface and its shader dependency.
    var worldReady = M("WorldDecor", "_Ready");
    var init = worldReady.Body.Instructions;
    if (init[2].OpCode != OpCodes.Stfld || init[2].Operand is not FieldReference { Name: "_font" })
        throw new InvalidOperationException("WorldDecor font initialization changed");
    while (init.Count > 3) init.RemoveAt(init.Count - 1);
    init.Add(Instruction.Create(OpCodes.Ret));
    worldReady.Body.Variables.Clear();

    // Remove the old sprites_bl lookup even from unreachable fallback code.
    var drawWorld = M("WorldDecor", "_Draw").Body.Instructions;
    var oldBranch = drawWorld.Single(i => i.OpCode.Code is Code.Brtrue or Code.Brtrue_S &&
        i.Previous?.Operand is MethodReference { Name: "DrawRealAsteroid" });
    var advance = (Instruction)oldBranch.Operand;
    if (drawWorld.IndexOf(advance) <= drawWorld.IndexOf(oldBranch) ||
        advance.Next?.Operand is not MethodReference { Name: "MoveNext" })
        throw new InvalidOperationException("WorldDecor asteroid traversal changed");
    while (oldBranch.Next != advance) drawWorld.RemoveAt(drawWorld.IndexOf(oldBranch) + 1);
    oldBranch.OpCode = OpCodes.Pop;
    oldBranch.Operand = null;
}
{
    // Preserve the existing scene tree, simulation and redraw cadence. The
    // retained draw lists contain only the new atlas images, plus optional F3.
    void ShipBody(MethodDefinition method, params Instruction[] code)
    {
        method.Body = new Mono.Cecil.Cil.MethodBody(method);
        var il = method.Body.GetILProcessor();
        foreach (var c in code) il.Append(c);
        il.Append(Instruction.Create(OpCodes.Ret));
    }
    MethodDefinition ShipMethod(string name) => M("ShipView", name);
    Instruction ShipStatic(string name) =>
        Instruction.Create(OpCodes.Ldsfld, T("ShipView").Fields.Single(f => f.Name == name));
    Instruction ShipArg(MethodDefinition method, int index) =>
        Instruction.Create(OpCodes.Ldarg, method.Parameters[index]);

    ShipBody(ShipMethod("_Draw"),
        Self(), Self(), Field("ShipView", "_roof"), Self(), Field("ShipView", "_lod"),
        Hook("ShipBody196"));
    var end = Instruction.Create(OpCodes.Nop);
    var canvas = T("ShipView").Fields.Single(f => f.Name == "_t");
    ShipBody(ShipMethod("DrawLive"),
        Self(), Arg(), Self(), Field("ShipView", "_lod"), Self(), Field("ShipView", "_zoom"),
        ShipStatic("SimTime"), Self(), Field("ShipView", "_shotT"),
        Self(), Field("ShipView", "_damageUntil"), Hook("ShipLive196"),
        ShipStatic("ShowDebug"), Instruction.Create(OpCodes.Brfalse, end),
        Self(), Arg(), Instruction.Create(OpCodes.Stfld, canvas),
        Self(), Instruction.Create(OpCodes.Call, ShipMethod("DrawDebug")),
        Self(), Self(), Instruction.Create(OpCodes.Stfld, canvas), end);

    ShipBody(ShipMethod("DrawLamps"), Self(), Arg(), Self(), Field("ShipView", "_lod"),
             Hook("ShipLights196"));
    // These previously appended procedural silhouettes or weapon fragments.
    foreach (string name in new[] { "DrawGuns", "EnsureRaceForm", "AnimateRaceForm" })
        ShipBody(ShipMethod(name));

    // A complete file-backed sprite does not need a captured viewport. Only
    // remove the SelectHull call and its loads; preserve FleetZoom, room LOD
    // and the room cache's selection and invalidation.
    var setZoom = ShipMethod("SetZoom");
    var capture = Invoke(setZoom, "SelectHull");
    var load = capture;
    for (int n = 0; n < 10; n++)
    {
        load = load.Previous;
        if (load.OpCode.Code is not (Code.Ldarg_0 or Code.Ldarg_1 or Code.Ldfld))
            throw new InvalidOperationException("Unexpected SelectHull arguments");
    }
    for (var cursor = load; cursor != capture.Next; cursor = cursor.Next)
    {
        cursor.OpCode = OpCodes.Nop;
        cursor.Operand = null;
    }

    var tile = ShipMethod("DrawTileHull");
    ShipBody(tile, Self(), Arg(), ShipArg(tile, 2), ShipArg(tile, 3), ShipArg(tile, 4), Hook("Template196"));
    var shaped = ShipMethod("DrawShapedArmor");
    var material = ShipMethod("DrawMaterialArmor");
    ShipBody(shaped, Self(), Arg(), ShipArg(shaped, 5), Hook("Armor196"));
    ShipBody(material, Self(), Arg(), ShipArg(material, 3), Hook("Armor196"));
    ShipBody(ShipMethod("ShapeIcon"), Hook("ArmorIcon196"));
    ShipBody(ShipMethod("MaterialIcon"), Hook("ArmorIcon196"));
    var palette = M("EditorScreen", "BuildPalette");
    var icon = Invoke(palette, "ShapeIcon");
    if (icon.Next.Operand is not MethodReference { Name: "set_Icon" })
        throw new InvalidOperationException("Unexpected editor brush binding");
    icon.Operand = H("BrushLabel196");
    icon.Next.OpCode = OpCodes.Nop;
    icon.Next.Operand = null;

    ShipBody(M("HullPieceLayer", "_Draw"), Self(), Self(), Field("HullPieceLayer", "Main"),
             Instruction.Create(OpCodes.Callvirt, M("Main", "get_Sim31")), Hook("ShipDebris196"));
}
{
    // Keep DrawRooms' two passes, missing-cell tests, cargo cache and layer
    // ownership. Only the painting callbacks change.
    MethodDefinition DeckMethod(string name) => M("ShipView", name);
    Instruction DeckStatic(string name) => Instruction.Create(OpCodes.Ldsfld,
        T("ShipView").Fields.Single(f => f.Name == name && f.IsStatic));
    Instruction DeckCall(string name) => Instruction.Create(OpCodes.Call, DeckMethod(name));
    Instruction DeckLocal(MethodDefinition src, int index, string type)
    {
        var v = src.Body.Variables[index];
        if (v.VariableType.FullName != type) throw new InvalidOperationException(src.FullName + " / " + type);
        return Instruction.Create(OpCodes.Ldloc, v);
    }
    void DeckBody(MethodDefinition src, params Instruction[] nodes)
    {
        src.Body = new MethodBody(src);
        var il = src.Body.GetILProcessor();
        foreach (var i in nodes) il.Append(i);
        il.Emit(OpCodes.Ret);
    }

    // Preserve the first instruction's identity. The door state loop has
    // branches and a finally handler that end at this precise instruction.
    void DeckRange(MethodDefinition src, int from, int until, params Instruction[] nodes)
    {
        var body = src.Body;
        var code = body.Instructions;
        var first = code.Single(i => i.Offset == from);
        var end = code.Single(i => i.Offset == until);
        int start = code.IndexOf(first);
        if (start >= code.IndexOf(end)) throw new InvalidOperationException(src.Name);
        first.OpCode = nodes[0].OpCode;
        first.Operand = nodes[0].Operand;
        for (int n = code.IndexOf(end) - 1; n > start; --n) code.RemoveAt(n);
        Insert(src, end, nodes.Skip(1).ToArray());
        var kept = code.ToHashSet();
        bool Missing(Instruction i) => i != null && !kept.Contains(i);
        if (code.Any(i => (i.Operand is Instruction d && Missing(d)) ||
                          (i.Operand is Instruction[] list && list.Any(Missing))) ||
            body.ExceptionHandlers.Any(e => Missing(e.TryStart) || Missing(e.TryEnd) ||
                Missing(e.HandlerStart) || Missing(e.HandlerEnd) || Missing(e.FilterStart)))
            throw new InvalidOperationException("Invalid deck control flow in " + src.FullName);
    }

    var quarters = DeckMethod("DrawCrewPart");
    DeckBody(quarters, Self(), Arg(), Instruction.Create(OpCodes.Ldarg_2), Instruction.Create(OpCodes.Ldarg_3),
             Instruction.Create(OpCodes.Ldarg, quarters.Parameters[3]), Hook("CrewDeck196"));
    var cabin = DeckMethod("DrawRoomPart");
    var getDef = (MethodReference)cabin.Body.Instructions.First(i =>
        i.Operand is MethodReference a && a.Name == "get_Def").Operand;
    DeckBody(cabin, Arg(), Instruction.Create(OpCodes.Ldarg_2), Instruction.Create(OpCodes.Ldarg_3),
        Instruction.Create(OpCodes.Ldarg, cabin.Parameters[3]), Instruction.Create(OpCodes.Ldarg_3),
        Instruction.Create(OpCodes.Callvirt, getDef), DeckCall("RoomOf"), Instruction.Create(OpCodes.Conv_I4),
        Self(), DeckCall("get_CargoFill"), Self(), DeckCall("get_AmmoFill"),
        Self(), Field("ShipView", "_lod"), Hook("Cabin196"));

    // Frames are included in the hatch sprites. Keep actual door positions,
    // agent proximity, locks, breach checks and opening/closing speeds.
    DeckBody(DeckMethod("DrawDoorFrames"));
    var leaves = DeckMethod("DrawDoorLeaves");
    var site = T("ShipView").NestedTypes.Single(n => n.Name == "DoorSite");
    Instruction DoorSite() => DeckLocal(leaves, 7, site.FullName);
    Instruction DoorValue(string name) => Instruction.Create(OpCodes.Ldfld, site.Fields.Single(f => f.Name == name));
    DeckRange(leaves, 0x0276, 0x0862, Self(), Field("ShipView", "_t"),
        DoorSite(), DoorValue("A"), DoorSite(), DoorValue("B"), DoorSite(), DoorValue("Open"),
        DoorSite(), DoorValue("Gate"), DeckLocal(leaves, 9, "System.Boolean"), Hook("Hatch196"));

    // The existing roof and LOD controlled live layer draws all crew exactly
    // once. Render them after the doors so moving suits pass over the sill.
    var live = DeckMethod("DrawInteriorLive");
    DeckRange(live, 0x00b2, 0x0187, Self(), Arg(), DeckLocal(live, 4, "Uzay.Sim.Ships.PlacedPart"),
        DeckLocal(live, 5, "Uzay.Game.ShipView/Room"), Instruction.Create(OpCodes.Conv_I4), Hook("Station196"));
    var afterDoors = Invoke(live, "DrawDoorLeaves").Next;
    Insert(live, afterDoors, Self(), Arg(), DeckStatic("SimTime"), DeckStatic("CrewDetail"), Hook("Interior196"));

    // Retain the method signatures expected by the binary. None should issue
    // any legacy paint commands if called through a preview or saved delegate.
    DeckBody(DeckMethod("DrawCrew"), Self(), Self(), Field("ShipView", "_t"),
             DeckStatic("SimTime"), DeckStatic("CrewDetail"), Hook("Interior196"));
    foreach (var old in new[] { "DrawAgents", "DrawRoomLife", "NewRoomLife", "DrawSitters" })
        DeckBody(DeckMethod(old));
}
// A196 effects. Binding by method names keeps this patch independent of IL offsets.
{
    ILProcessor FxBody(MethodDefinition method)
    {
        method.Body = new MethodBody(method);
        return method.Body.GetILProcessor();
    }

    void FxRedirect(string type, string name, string hook, bool includeTime = false)
    {
        var method = M(type, name);
        var il = FxBody(method);
        if (method.HasThis) il.Append(Self());
        foreach (var p in method.Parameters) il.Emit(OpCodes.Ldarg, p);
        if (includeTime) il.Emit(OpCodes.Ldsfld, T("ShipView").Fields.Single(x => x.Name == "SimTime"));
        il.Append(Hook(hook));
        il.Emit(OpCodes.Ret);
    }

    void FxTexture(string type, string method, string sheet, int index)
    {
        var il = FxBody(M(type, method));
        il.Emit(OpCodes.Ldstr, sheet);
        il.Emit(OpCodes.Ldc_I4, index);
        il.Append(Hook("FxTexture"));
        il.Emit(OpCodes.Ret);
    }

    // Keep incoming jumps and exception regions valid. Reject a source revision
    // that has introduced another entry point in a replaced block.
    void FxRemove(MethodDefinition method, Instruction first, Instruction last)
    {
        var instructions = method.Body.Instructions;
        int start = instructions.IndexOf(first), count = instructions.IndexOf(last) - start + 1;
        if (start < 0 || count < 1) throw new InvalidOperationException(method.FullName);
        var removed = instructions.Skip(start).Take(count).ToHashSet();
        foreach (var op in instructions)
        {
            if (removed.Contains(op)) continue;
            if (op.Operand is Instruction jump && removed.Contains(jump) ||
                op.Operand is Instruction[] targets && targets.Any(removed.Contains))
                throw new InvalidOperationException("Unexpected branch into " + method.FullName);
        }
        foreach (var h in method.Body.ExceptionHandlers)
            if (removed.Contains(h.TryStart) || removed.Contains(h.TryEnd) ||
                removed.Contains(h.HandlerStart) || removed.Contains(h.HandlerEnd) || removed.Contains(h.FilterStart))
                throw new InvalidOperationException("Unexpected handler in " + method.FullName);
        for (int i = count - 1; i >= 0; i--) instructions.RemoveAt(start + i);
    }

    var emission = FxBody(M("EmitView", "_Draw"));
    emission.Append(Self());
    emission.Append(Field("EmitView", "Source"));
    var done = Instruction.Create(OpCodes.Ret);
    emission.Emit(OpCodes.Brfalse, done);
    emission.Append(Self());
    emission.Append(Self());
    emission.Append(Field("EmitView", "Source"));
    emission.Append(Self());
    emission.Append(Field("EmitView", "Source"));
    emission.Emit(OpCodes.Callvirt, M("ShipView", "get_VisualThrust"));
    emission.Emit(OpCodes.Ldsfld, T("ShipView").Fields.Single(f => f.Name == "SimTime"));
    emission.Append(Hook("FxEmit"));
    emission.Append(done);
    FxRedirect("EngineFx", "Draw", "FxJet");
    FxRedirect("EmitView", "DrawFlame", "FxEngineBox", true);
    FxTexture("Glow", "get_Soft", "glow", 0);
    FxTexture("Glow", "get_Hot", "glow", 1);
    FxTexture("Glow", "get_Ring", "glow", 12);
    FxTexture("Glow", "Radial", "glow", 0);
    FxTexture("SmokeFx", "get_Atlas", "fx", 4);
    FxTexture("GpuFx", "get_Puff", "fx", 5);
    FxTexture("GpuFx", "get_Chunk", "glow", 10);
    FxTexture("GpuFx", "get_Flare", "glow", 13);
    FxTexture("GpuFx", "get_Streak", "glow", 2);
    FxTexture("GpuFx", "get_Thin", "glow", 12);

    // Particle setup retains the bounded emitter pool, authored motion curves
    // and color ramps. Texture selection and resolution scaling run once.
    var make = M("GpuFx", "Make");
    var textures = make.Body.Instructions.Where(i => i.Operand is MethodReference mr &&
        mr.Name == "set_Texture" && mr.DeclaringType.FullName == "Godot.GpuParticles2D").ToArray();
    if (textures.Length != 7) throw new InvalidOperationException("Unexpected GPU effect count");
    foreach (var setter in textures)
    {
        var start = setter.Previous;
        while (start.Previous.Operand is not MethodReference { Name: "set_Lifetime" }) start = start.Previous;
        FxRemove(make, start, setter);
    }
    Insert(make, Invoke(make, "set_ProcessMaterial").Next,
        Instruction.Create(OpCodes.Ldloc_2), Arg(), Hook("FxParticle"));
    var burst = M("GpuFx", "Burst");
    var change = Invoke(burst, "set_Texture");
    var startDebris = burst.Body.Instructions.Single(i => i.Operand is string s && s == "debris_plate").Previous;
    FxRemove(burst, startDebris, change);

    // The old smoke shader expected a packed table of synthetic density fields.
    // Keep culling, drift, growth, rotation, age and tint. Send one cell per puff.
    var ready = M("SmokeFx", "_Ready");
    FxRemove(ready, Invoke(ready, "set_ZIndex").Next, Invoke(ready, "set_Material"));
    var step = M("SmokeFx", "Step");
    var shader = step.Body.Instructions.Single(i => i.Operand is FieldReference { Name: "_mat" });
    // Branches to the old 'ldarg.0' now load the receiver of QueueRedraw.
    FxRemove(step, shader, Invoke(step, "SetShaderParameter").Next);
    var smoke = M("SmokeFx", "_Draw");
    var afterAlpha = smoke.Body.Instructions.Single(i => i.OpCode == OpCodes.Stfld &&
        i.Operand is FieldReference { Name: "A" }).Next;
    var primitive = Invoke(smoke, "DrawPrimitive");
    var puff = T("SmokeFx").NestedTypes.Single(n => n.Name == "P");
    Insert(smoke, afterAlpha, Self(), Instruction.Create(OpCodes.Ldloc_2),
        Instruction.Create(OpCodes.Ldfld, puff.Fields.Single(f => f.Name == "Pos")),
        Instruction.Create(OpCodes.Ldloc, smoke.Body.Variables[4]),
        Instruction.Create(OpCodes.Ldloc_3), Instruction.Create(OpCodes.Ldloc, smoke.Body.Variables[5]),
        Instruction.Create(OpCodes.Ldloc_2),
        Instruction.Create(OpCodes.Ldfld, puff.Fields.Single(f => f.Name == "Rot")), Hook("FxSmoke"));
    FxRemove(smoke, afterAlpha, primitive);

    FxRedirect("CombatFx", "ArsenalShot", "FxShot");
    FxRedirect("CombatFx", "DrawMiningArt", "FxMining");
    var combatDraw = M("CombatFx", "_Draw");
    var shotBranch = Invoke(combatDraw, "ArsenalShot").Next;
    if (shotBranch.OpCode.Code != Code.Brtrue && shotBranch.OpCode.Code != Code.Brtrue_S)
        throw new InvalidOperationException("Unexpected projectile fallback");
    FxRemove(combatDraw, shotBranch.Next, ((Instruction)shotBranch.Operand).Previous);
    shotBranch.OpCode = OpCodes.Pop;
    shotBranch.Operand = null;
    foreach (var type in new[] { "CombatFx", "ShipFx" })
    foreach (var method in T(type).Methods.Where(m => m.HasBody))
    foreach (var op in method.Body.Instructions)
    {
        if (op.Operand is not MethodReference mr || mr.DeclaringType.FullName != "Godot.CanvasItem") continue;
        var entry = mr.Name switch {
            "DrawArc" => "FxShield", "DrawLine" => "FxBeam", "DrawPolyline" => "FxArc",
            "DrawRect" => "FxScar", "DrawColoredPolygon" => "FxFlare",
            "DrawCircle" => type == "ShipFx" ? "FxPuff" : "FxHalo", _ => null
        };
        if (entry == null) continue;
        op.OpCode = OpCodes.Call;
        op.Operand = H(entry);
    }
}
foreach(var t in mod.GetTypes())foreach(var m in t.Methods.Where(m=>m.HasBody))
 foreach(var i in m.Body.Instructions)if(i.OpCode.OperandType==OperandType.ShortInlineBrTarget){
   var op=typeof(OpCodes).GetField(i.OpCode.Code.ToString()[..^2]);if(op!=null)i.OpCode=(OpCode)op.GetValue(null)!;
 }
mod.Write(Path.Combine(dst,"Uzay.dll"));
File.Copy(next.FileName,Path.Combine(dst,"SpaceNext.dll"),true);
