using SpaceNext;
using System.Security.Cryptography;
using Godot;
void Require(bool ok){if(!ok)throw new Exception("verification failed");}
var keys=new HashSet<string>();
foreach(string ore in new[]{"rock","ice","crystal"})for(int v=0;v<3;v++){
 byte[] b=Enumerable.Repeat((byte)255,256*256*4).ToArray();
 int key=Hooks.Fracture(v,b,256,ore);
 byte[] alpha=b.Where((_,i)=>i%4==3).ToArray();
 var id=Convert.ToHexString(SHA256.HashData(alpha));
 Require(keys.Add(id)&&alpha[0]==0&&alpha[128*256+128]==255);
 Console.WriteLine($"{ore}{v} cache={key} alpha>=128 {alpha.Count(k=>k>=128)} hash={id}");
}
foreach(float a in new[]{.31f,2.4f,4.72f}){
 float min=1000,maxStep=0,maxTurn=0;float[] heading=new float[3];int[] dwell={0,0,0};
 Vector2[] old=new Vector2[3];
 for(int i=0;i<3600;i++){
  for(int k=0;k<3;k++){
   var l=Hooks.Lane(i/60f,a,k);
   if(l.Docked>.92f)dwell[k]++;
   if(i>0)maxStep=Math.Max(maxStep,old[k].DistanceTo(l.Pos));
   if(i>0)maxTurn=Math.Max(maxTurn,Math.Abs(l.Heading-heading[k]));heading[k]=l.Heading;old[k]=l.Pos;
   for(int j=0;j<k;j++)min=Math.Min(min,old[j].DistanceTo(l.Pos));
  }
 }
 Console.WriteLine($"angle={a} minSpacing={min} R maxStep={maxStep} R maxTurn={maxTurn} rad dwell={string.Join(',',dwell)}");
 Require(min>.23f&&maxTurn<.1f&&maxStep<.01f&&dwell.All(n=>n>0));
}
var pool=new List<int>(1500);
for(int k=0;k<5;k++){
 for(int n=0;n<1500;n++)pool.Add(n);
 for(int j=pool.Count-1;j>=0;j--)if(pool[j]%3!=0)Hooks.Recycle(pool,j);
 Require(pool.Count==500&&pool.Distinct().Count()==500&&pool.All(x=>x%3==0));
 while(pool.Count>0)Hooks.Recycle(pool,pool.Count/2);
 Require(pool.Count==0&&pool.Capacity==1500);
}
Console.WriteLine("PASS pool 5 x 1500");
{
    var pending = new List<int>();
    int cursor = 0;
    for (int n = 0; n < 9600; n++)
        Hooks.FleetSpawn(pending, n, 1600, ref cursor);
    Require(pending.Count == 1600 && pending.Distinct().Count() == 1600 && pending.Min() == 8000);
    foreach (int limit in new[] { 400, 900, 1600, 400, 0, 1, 900 })
    {
        for (int n = 0; n < limit * 2 + 1; n++)
        {
            if (pending.Count > 0 && n % 9 == 4) Hooks.Recycle(pending, pending.Count / 2);
            int old = pending.Count;
            Hooks.FleetSpawn(pending, n, limit, ref cursor);
            Require(pending.Count == Math.Min(old + 1, limit));
            Require(limit == 0 || pending.Contains(n));
        }
    }
    foreach (var dt in new[] { .3f, .3f, .5f, 1f, 1.5f, 10f, 0f, .5f })
        foreach (var basis in new[] { .985f, .96f, .72f })
            Require(Hooks.FleetDrag(basis, dt) == Mathf.Pow(basis, dt));
    Console.WriteLine("PASS saturated pool, capacity changes, drag factors");
}
{
    var b = new FrameBudget();
    void Frames(int n, double ms) { for (int i = 0; i < n; i++) b.Sample(ms); }
    Frames(500, 16.68);
    Require(b.Level == 0);
    b.Sample(140);
    Frames(60, 16.6);
    Require(b.Level == 0);
    Frames(24, 21);
    Require(b.Level == 1);
    Frames(18, 35);
    Require(b.Level == 2);
    Frames(50, 12);
    Require(b.Level == 2);
    Frames(500, 16.67);
    Require(b.Level == 0);
    Frames(100, 48);
    b.Reset();
    Frames(100, 1000);
    Require(b.Level == 0);
    Console.WriteLine("PASS 60 Hz, single hitch, pressure, recovery, reset, suspension");
}
{
    for (int n = 0; n <= 256; n++)
    {
        var hull = new Uzay.Sim.Data.HullDef {
            Id = "check", Layout = new[] { "", "....", new string('x', n / 3), "." + new string('#', n - n / 3) + "." }
        };
        Require(Hooks.DisplayWidth(hull) == hull.Width && Hooks.DisplaySize(hull) == hull.SizeClass);
    }
    Console.WriteLine("PASS 257 hull widths and size classes");
}
{
    int count = Uzay.Game.ShipFx.Max;
    var buffer = new float[count * 12];
    for (int round = 0; round < 2; round++)
    for (int i = 0; i < count; i++) {
        var center = new Vector2(i * .25f - 830f, i * -.75f + 70f + round);
        var tint = new Color(.8f, .3f, i / (float)count, .2f - round * .1f);
        float radius = 1.5f + (i % 16);
        int off = i * 12;
        TrailBatch.Pack(buffer, off, center, radius, tint);
        Require(buffer[off] == 2 * radius && buffer[off+5] == 2 * radius);
        Require(buffer[off+1] == 0 && buffer[off+2] == 0 && buffer[off+4] == 0 && buffer[off+6] == 0);
        Require(buffer[off+3] == center.X && buffer[off+7] == center.Y);
        Require(buffer[off+8] == tint.R && buffer[off+9] == tint.G && buffer[off+10] == tint.B && buffer[off+11] == tint.A);
    }
    Console.WriteLine("PASS 3200 trail instance transforms and colors");
}
