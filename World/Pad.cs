using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal enum Act { Attack, Jump, Down, Dash, Use, Evolve, Build, Whistle, Focus, ZoomIn, ZoomOut, Item, Power, Panel }

// Entrées d’un joueur : clavier, souris ou manette, sans distinction pour le reste du jeu.
internal sealed class Pad
{
    public readonly int Player;
    public Vector2 Move,Look;
    readonly bool[] now=new bool[14],before=new bool[14];
    public bool Mouse;
    // Pilotage automatique des tests.
    public Vector2? BotMove; public readonly HashSet<Act> Bot=new();
    public float SinceLook=9;
    static readonly Key[][] Keys={
        new[]{Key.J,Key.Space,Key.C,Key.Shift,Key.F,Key.E,Key.B,Key.R,Key.T,Key.Pageup,Key.Pagedown,Key.Q,Key.V,Key.Tab},
        new[]{Key.Enter,Key.L,Key.K,Key.J,Key.I,Key.U,Key.H,Key.O,Key.P,Key.M,Key.N,Key.Y,Key.Semicolon,Key.Backspace}};
    static readonly string[][] Names={
        new[]{"Clic","Espace","C","Maj","F","E","B","R","T","Molette +","Molette −","","","Tab"},
        new[]{"Entrée","L","K","J","I","U","H","O","P","","","","","Retour"}};
    static readonly JoyButton[] Buttons={JoyButton.X,JoyButton.A,JoyButton.LeftStick,JoyButton.B,JoyButton.Y,JoyButton.Back,JoyButton.DpadDown,JoyButton.LeftShoulder,JoyButton.DpadUp,JoyButton.Invalid,JoyButton.DpadLeft,JoyButton.DpadRight,JoyButton.RightShoulder,JoyButton.RightStick};
    static readonly string[] Labels={"X","A","L3","B","Y","Select","▼","LB","▲","","◄","►","RB","R3"};
    public Pad(int player)=>Player=player;

    // Un appui plus court qu’une image reste pris en compte.
    public static readonly HashSet<Key> Taps=new(); public static bool Click;
    internal static bool Phys(Key k)=>Input.IsPhysicalKeyPressed(k) || Taps.Contains(k);
    int Joy(int heroes)
    {
        var pads=Input.GetConnectedJoypads();
        if(pads.Count==0) return -1;
        if(heroes==1) return pads[0];
        return pads.Count==1 ? (Player==1 ? pads[0] : -1) : pads[Math.Min(Player,pads.Count-1)];
    }
    bool usingPad;
    // Le nom affiché suit la disposition du clavier : A en AZERTY, Q en QWERTY.
    internal static string Cap(Key k) { var c=DisplayServer.GetName()=="headless"?k:DisplayServer.KeyboardGetKeycodeFromPhysical(k); string n=OS.GetKeycodeString(c==Key.None?k:c); return n.Length==1?n:k switch { Key.Semicolon=>"M",_=>n }; }
    public string Name(Act a)
    {
        if(usingPad) return Labels[(int)a];
        string n=Names[Player][(int)a];
        return a is Act.Attack or Act.Jump or Act.Dash or Act.Panel || n.StartsWith("Mol")?n:Cap(Keys[Player][(int)a]);
    }
    public static string JoyName(Act a)=>Labels[(int)a];
    public string MoveName=>usingPad ? "Stick" : Player==0 ? Cap(Key.W)+Cap(Key.A)+Cap(Key.S)+Cap(Key.D) : "Flèches";

    public void Read(int heroes,Vector2 mouse,float dt)
    {
        Array.Copy(now,before,now.Length);
        Move=Vector2.Zero; Look=Vector2.Zero;
        for(int i=0;i<now.Length;i++) now[i]=Bot.Contains((Act)i);
        if(BotMove is {} auto) { Move=auto; return; }
        bool solo=heroes==1;
        if(Player==0) Move=new((Phys(Key.D)?1:0)-(Phys(Key.A)?1:0),(Phys(Key.S)?1:0)-(Phys(Key.W)?1:0));
        if(Player==1 || solo) Move+=new Vector2((Phys(Key.Right)?1:0)-(Phys(Key.Left)?1:0),(Phys(Key.Down)?1:0)-(Phys(Key.Up)?1:0));
        for(int i=0;i<now.Length;i++)
            if(Phys(Keys[Player][i])) now[i]=true;
        if(Player==0)
        {
            Look=mouse*.0032f;
            if(!solo && Phys(Key.J)) now[0]=false; // J sert au second joueur
            if(Mouse && (Click || Input.IsMouseButtonPressed(MouseButton.Left))) now[0]=true;
            if(!solo && Phys(Key.G)) now[0]=true;
        }
        int joy=Joy(heroes);
        if(joy>=0)
        {
            var stick=new Vector2(Input.GetJoyAxis(joy,JoyAxis.LeftX),Input.GetJoyAxis(joy,JoyAxis.LeftY));
            var look=new Vector2(Input.GetJoyAxis(joy,JoyAxis.RightX),Input.GetJoyAxis(joy,JoyAxis.RightY));
            if(stick.Length()>.2f) { Move=stick; usingPad=true; }
            else if(Move!=Vector2.Zero) usingPad=false;
            if(look.Length()>.18f) Look+=look*dt*2.6f;
            for(int i=0;i<now.Length;i++) if(Buttons[i]!=JoyButton.Invalid && Input.IsJoyButtonPressed(joy,Buttons[i])) { now[i]=true; usingPad=true; }
            if(Input.GetJoyAxis(joy,JoyAxis.TriggerRight)>.5f) now[(int)Act.Attack]=true;
            if(Input.GetJoyAxis(joy,JoyAxis.TriggerLeft)>.5f) now[(int)Act.Down]=true;
        }
        if(Move.Length()>1) Move=Move.Normalized();
        SinceLook=Look.Length()>.0005f ? 0 : SinceLook+dt;
    }
    public bool Held(Act a)=>now[(int)a];
    public bool Hit(Act a)=>now[(int)a] && !before[(int)a];
    public void Swallow() { for(int i=0;i<now.Length;i++) before[i]=now[i]=true; }
}
