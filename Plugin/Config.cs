using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
using Torch;
using VRage;
using VRageMath;

namespace StalkR.AsteroidOres
{
    internal interface IZone
    {
        bool AllOres { get; }
        HashSet<string> Ores { get; }
        double AsteroidMinSize { get; }
        bool RemoveIceAsteroids { get; }
    }
    
    public class Config : ViewModel, IZone
    {
        private bool _Debug = false;
        public bool Debug { get => _Debug; set => SetValue(ref _Debug, value); }

        private bool _AllOres = true;
        private HashSet<string> _Ores = new HashSet<string>();
        private HashSet<Zone> _Zones = new HashSet<Zone>();
        private double _AsteroidMinSize = 0;
        private bool _RemoveIceAsteroids = false;

        public bool AllOres { get => _AllOres; set => SetValue(ref _AllOres, value); }
        public HashSet<string> Ores { get => _Ores; set => SetValue(ref _Ores, value); }
        public HashSet<Zone> Zones { get => _Zones; set => SetValue(ref _Zones, value); }
        
        public double AsteroidMinSize { get => _AsteroidMinSize; set => SetValue(ref _AsteroidMinSize, value); }
        public bool RemoveIceAsteroids { get => _RemoveIceAsteroids; set => SetValue(ref _RemoveIceAsteroids, value); }
        
        public class Zone : ViewModel, IZone
        {
            private string _Name = null;
            private string _Tag = null;
            private bool _AllOres = true;
            private HashSet<string> _Ores = new HashSet<string>();

            // for a spherical cluster
            private SerializableVector3D _Center = Vector3D.Zero;
            private double _MaxRadius = 0;

            // for an asteroid ring, intersect 2 spheres + 2 planes to end up with a washer shape
            // a CloudLayer with RotationAxis 0/0/0 would have its asteroid ring on the Y plane (default).
            // If HeightVector is set it will be used as the ring plane's normal vector instead of HeightPlane. 
            private double _MinRadius = 0;
            private double _Height = 0; // total height; only checked if non-zero
            private string _HeightPlane = "Y";
            private SerializableVector3D _HeightVector = Vector3D.Zero; 

            private double _AsteroidMinSize = 0;
            private bool _RemoveIceAsteroids = false;

            public string Name { get => _Name; set => SetValue(ref _Name, value); }
            public string Tag { get => _Tag; set => SetValue(ref _Tag, value); }
            public bool AllOres { get => _AllOres; set => SetValue(ref _AllOres, value); }
            public HashSet<string> Ores { get => _Ores; set => SetValue(ref _Ores, value); }
            public Vector3D Center { get => _Center; set => SetValue(ref _Center, value); }
            public double MaxRadius { get => _MaxRadius; set => SetValue(ref _MaxRadius, value); }
            public double MinRadius { get => _MinRadius; set => SetValue(ref _MinRadius, value); }
            public double Height { get => _Height; set => SetValue(ref _Height, value); }
            public string HeightPlane { get => _HeightPlane; set => SetValue(ref _HeightPlane, value); }
            public Vector3D HeightVector { get => _HeightVector; set => SetValue(ref _HeightVector, value); }
            
            public double AsteroidMinSize { get => _AsteroidMinSize; set => SetValue(ref _AsteroidMinSize, value); }
            public bool RemoveIceAsteroids { get => _RemoveIceAsteroids; set => SetValue(ref _RemoveIceAsteroids, value); }

            internal bool Contains(Vector3D position)
            {
                var d2 = Vector3D.DistanceSquared(position, this.Center);
                if ((d2 > this.MaxRadius * this.MaxRadius)  || (d2 < this.MinRadius * this.MinRadius)) return false;
                if (this.Height == 0) return true;

                if (this.HeightVector == Vector3D.Zero)
                {
                    // Plane-aligned ring
                    double hp = 0;
                    switch (this.HeightPlane)
                    {
                        case "X": hp = this.Center.X - position.X; break;
                        case "Y": hp = this.Center.Y - position.Y; break;
                        case "Z": hp = this.Center.Z - position.Z; break;
                    }

                    if ((hp > this.Height / 2) || (hp < -this.Height / 2)) return false;
                }
                else
                {
                    // Tilted ring
                    var relativePosition = position - this.Center;
                    var distanceFromPlane = Math.Abs(relativePosition.Dot(this.HeightVector.Normalized()));
                    if (distanceFromPlane > this.Height / 2) return false;
                }

                return true;
            }

            internal bool Contains(ref BoundingBoxD bounds)
            {
                var outerSphere = new BoundingSphereD(Center, MaxRadius);
                if (!bounds.Intersects(ref outerSphere)) return false;

                if (MinRadius > 0)
                {
                    var innerSphere = new BoundingSphereD(Center, MinRadius);
                    if (innerSphere.Contains(ref bounds) == ContainmentType.Contains) return false;
                }

                if (Height == 0) return true;

                if (HeightVector == Vector3D.Zero)
                {
                    // Plane-aligned ring
                    Vector3D extent = Vector3D.Zero;
                    switch (this.HeightPlane)
                    {
                        case "X": extent = new Vector3D(Height / 2, MaxRadius, MaxRadius); break;
                        case "Y": extent = new Vector3D(MaxRadius, Height / 2, MaxRadius); break;
                        case "Z": extent = new Vector3D(MaxRadius, MaxRadius, Height / 2); break;
                    }

                    var ringBounds = new BoundingBoxD(Center - extent, Center + extent);
                    return ringBounds.Intersects(bounds);
                }
                
                // TODO: Tilted ring support. For now, fail safe and assume it's contained.
                return true;
            }

            public override string ToString()
            {
                return $"{Name ?? "Unnamed"} X:{Center.X} Y:{Center.Y} Z:{Center.Z} max:{MaxRadius} min:{MinRadius} h:{Height}";
            }
        }
    }
}
