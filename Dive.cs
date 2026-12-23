using Godot;
using System;
using System.Collections.Generic;

public partial class Bassin
{
    bool dive;
    bool Diving=>dive && !classic && !cover && !pool.Extinct && !pool.Delegated;
    Node3D? seafloor;
    readonly Dictionary<int,Node3D> bodies=new();
    readonly List<Node3D> algae=new();
    readonly Dictionary<Color,StandardMaterial3D> surfaces=new();
    readonly SphereMesh bead=new() { RadialSegments=16,Rings=8, Radius=1, Height=2 };

    static Vector3 Position3(Vector2 p)=>new((p.X-640)/40,0,(p.Y-360)/34);
    MeshInstance3D Oval(Node3D parent,Vector3 position,Vector3 size,Color color)
    {
        if(!surfaces.TryGetValue(color,out var material))
        {
            material=new StandardMaterial3D { AlbedoColor=color,Roughness=.46f,
                EmissionEnabled=true,Emission=color,EmissionEnergyMultiplier=.28f };
            surfaces[color]=material;
        }
        var shape=new MeshInstance3D {Mesh=bead,MaterialOverride=material,Position=position,Scale=size};
        parent.AddChild(shape);
        return shape;
    }

    void CreateReef()
    {
        seafloor=new Node3D();
        AddChild(seafloor);
        var camera=new Camera3D { Projection=Camera3D.ProjectionType.Orthogonal,Size=18,
            Position=new Vector3(0,20,12),Current=true };
        seafloor.AddChild(camera);
        camera.LookAt(Vector3.Zero);
        seafloor.AddChild(new DirectionalLight3D { RotationDegrees=new Vector3(-58,23,0),LightEnergy=1.5f });
        var floor=new MeshInstance3D { Mesh=new BoxMesh { Size=new Vector3(40,1,29) },
            Position=new Vector3(0,-2,0), MaterialOverride=new StandardMaterial3D { AlbedoColor=new("0b3847") } };
        seafloor.AddChild(floor);
        var random=new Random(pool.Seed);
        for(int i=0;i<165;i++)
        {
            float x=32*random.NextSingle()-16,z=21*random.NextSingle()-10;
            float size=.16f+random.NextSingle()*.45f;
            Oval(seafloor,new(x,-1.47f,z),new(size,.23f,size*.76f),i%2==0?new("12536a"):new("145265"));
            if(x< -6 || Math.Abs(z)>8)
                for(int j=-1;j<=1;j++)
                {
                    var leaf=Oval(seafloor,new(x+j*.13f,-1.06f,z),new(.07f,size+.15f,.12f),j==0?new("178472"):new("197568"));
                    leaf.Rotation=new(0,0,j*.37f);
                }
        }
    }

    Node3D Swimmer(Origins.Cell a)
    {
        var root=new Node3D();
        seafloor!.AddChild(root);
        Color color=a.Kind switch { Origins.Species.Hunter=>Coral,Origins.Species.Grazer=>Gold,_=>Mint };
        var traits=a.Genes.Traits;
        Oval(root,Vector3.Zero,new(1.14f,.66f,.79f),color);
        Oval(root,new(-.82f,0,0),new(.66f,.38f,.46f),color.Darkened(.17f));
        for(int j=0;j<traits[2];j++)
            Oval(root,new(-.46f+.22f*j,.31f,0),new(.56f,.40f+.035f*j,.77f),new Color("688da4").Lightened(.09f*j));
        for(int side=-1;side<=1;side+=2)
        {
            Oval(root,new(.58f,.39f,.39f*side),new(.29f,.29f,.29f),Ice);
            Oval(root,new(.72f,.55f,.42f*side),new(.16f,.16f,.16f),Ink);
            for(int j=0;j<traits[6];j++)
                Oval(root,new(.08f-j*.16f,.48f,side*.46f),new(.048f,.11f,.32f),new("ff9aba")).Rotation=new(side*.54f,0,0);
            var fin=Oval(root,new(-.28f,0,.79f*side),new(.54f,.115f,.37f+.15f*traits[4]),color.Darkened(.18f));
            fin.Rotation=new(0,.52f*side,0);
            Oval(root,new(-1.48f,0,.24f*side),new(.53f,.16f,.27f),color).Rotation=new(0,.62f*side,0);
            for(int j=0;j<traits[5];j++)
            {
                Oval(root,new(.98f-.11f*j,.17f,(.57f+.14f*j)*side),new(.62f,.04f,.04f),Mint).Rotation=new(0,-side*(.28f+.17f*j),0);
                Oval(root,new(1.56f-.16f*j,.17f,(.74f+.22f*j)*side),new(.09f,.09f,.09f),Mint);
            }
            for(int j=0;j<traits[0];j++)
                Oval(root,new(.87f-.14f*j,0,(.64f+.17f*j)*side),new(.53f,.10f,.11f),Gold);
            int teeth=traits[1]+(a.Kind==Origins.Species.Hunter?1:0);
            for(int j=0;j<teeth;j++)
                Oval(root,new(1.11f-.07f*j,0,(.12f+.17f*j)*side),new(.19f,.15f,.08f),Ice);
            for(int j=0;j<traits[3];j++) Oval(root,new(-.71f+.33f*j,.56f,side*.44f),new(.1f,.33f,.08f),Ice);
        }
        var halo=new MeshInstance3D { Name="Halo", Mesh=new TorusMesh {InnerRadius=1.63f,OuterRadius=1.72f},
            MaterialOverride=surfaces[Ice],Position=new(0,-.55f,0) };
        root.AddChild(halo);
        return root;
    }

    void RefreshDive()
    {
        if(!Diving)
        {
            if(seafloor!=null)
            {
                seafloor.QueueFree();
                seafloor=null;
                bodies.Clear(); algae.Clear();
            }
            return;
        }
        if(seafloor==null) CreateReef();
        foreach(int id in new List<int>(bodies.Keys))
            if(!pool.Cells.Exists(c=>c.Id==id)) { bodies[id].QueueFree(); bodies.Remove(id); }
        foreach(var a in pool.Cells)
        {
            if(!bodies.TryGetValue(a.Id,out var model)) bodies[a.Id]=model=Swimmer(a);
            model.Position=Position3(a.P)+Vector3.Up*(.07f*Mathf.Sin(3*clock+a.Id));
            model.Scale=new Vector3(a.Body.Length/1.14f,a.Radius,a.Body.Width/.79f)/40;
            model.Rotation=new(0,-a.Facing.Angle(),.07f*Mathf.Sin(6*clock+a.Id));
            model.GetNode<MeshInstance3D>("Halo").Visible=a.Id==pool.Controlled;
        }
        while(algae.Count<pool.Food.Count) algae.Add(Oval(seafloor!,Vector3.Zero,new(.13f,.13f,.13f),Mint));
        for(int i=0;i<algae.Count;i++)
        {
            algae[i].Visible=i<pool.Food.Count;
            if(algae[i].Visible) algae[i].Position=Position3(pool.Food[i]);
        }
    }
}
