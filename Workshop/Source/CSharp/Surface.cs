// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
namespace Demeisen.Council;

// A read-only registration test. A sample refers to a real triangle, never a new decal or a texture edit.
readonly record struct Hit(int PartId, int Triangle, int A, int B, int C, float U, float W)
{
    public V Follow(Shape[] pose)
    {
        var v = pose[PartId].Positions;
        return v[A] + (v[B]-v[A])*U + (v[C]-v[A])*W;
    }
    public V Normal(Shape[] pose)
    {
        var v = pose[PartId].Positions;
        return Unit(V.Cross(v[B]-v[A],v[C]-v[A]));
    }
    public static Hit? Cast(Actor actor, Shape[] pose, Camera eye, float x, float y)
    {
        // Keep the ray origin near a small UA model to avoid loss of spatial precision.
        var start = eye.ToPlane(x,y) + eye.View*Math.Min(256f,2*(eye.Width+eye.Height)/eye.Scale);
        V direction = -eye.View;
        Hit? best = null;
        double closest = double.PositiveInfinity;
        for(int m=0;m<actor.Parts.Length;m++)
        {
            var index = actor.Parts[m].Faces;
            var v = pose[m].Positions;
            for(int i=0;i<index.Length;i+=3)
            {
                int a=index[i],b=index[i+1],c=index[i+2];
                V p=v[a], edge1=v[b]-p, edge2=v[c]-p;
                var h=V.Cross(direction,edge2);
                float det=V.Dot(edge1,h);
                if(Math.Abs(det)<1e-9f) continue;
                var fromP=start-p;
                float u=V.Dot(fromP,h)/det;
                if(u<0 || u>1) continue;
                var q=V.Cross(fromP,edge1);
                float w=V.Dot(direction,q)/det;
                if(w<0 || u+w>1) continue;
                double d=V.Dot(edge2,q)/det;
                if(d<0 || d>=closest) continue;
                closest=d;
                best=new Hit(m,i/3,a,b,c,u,w);
            }
        }
        return best;
    }
}

readonly record struct Camera(V Right, V Up, V View, V Center, float Scale, int Width, int Height)
{
    public V Project(V p)
    {
        V delta = p-Center;
        return new(Width*.5f + V.Dot(delta,Right)*Scale, Height*.5f - V.Dot(delta,Up)*Scale, V.Dot(delta,View));
    }
    public V ToPlane(float x, float y) => Center + ((x-Width*.5f)*Right - (y-Height*.5f)*Up)/Scale;
}
