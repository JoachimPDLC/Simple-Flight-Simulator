using Godot;
using SFS;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

[GlobalClass]
public partial class NavPointGen : Node3D
{
    private struct Point<T> where T : INumber<T>, IMinMaxValue<T>
    {
        public T x;
        public T y;
        public T z;

        static public Point<T> MaxValue = new(T.MaxValue);

        public Point(T x, T y, T z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public Point(Point<T> other)
        {
            this.x = other.x;
            this.y = other.y;
            this.z = other.z;
        }

        public Point(T value)
        {
            this.x = value;
            this.y = value;
            this.z = value;
        }

        readonly public bool IsInvalid()
        {
            return x == T.MaxValue &&
                   y == T.MaxValue &&
                   z == T.MaxValue;
        }
        public static bool operator ==(Point<T> first, Point<T> second)
        {
            return first.x == second.x &&
                   first.y == second.y &&
                   first.z == second.z;
        }
        public static bool operator !=(Point<T> first, Point<T> second)
        {
            return !(first.x == second.x &&
                     first.y == second.y &&
                     first.z == second.z);
        }

        readonly public override bool Equals(object obj)
        {
            if (obj is not Point<T>)
                return false;

            Point<T> other = (Point<T>)obj;
            return this.x == other.x &&
                   this.y == other.y &&
                   this.z == other.z;
        }

        readonly public override int GetHashCode()
        {
            return HashCode.Combine(x, y, z);
        }
    }

    [Export] private CollisionObject3D m_collisionInfoHolder;
    [Export] private BoxShape3D m_boxShape;

    private PhysicsShapeQueryParameters3D m_query = new();
    
    [Export] private float m_minHeight;
    [Export] private float m_maxHeight;
    [Export] private float m_width;
    // Number of divisions horizontally
    [Export] private int m_numDivH;
    // Number of divisions vertically
    [Export] private int m_numDivV;
    [Export] private bool m_drawPoints = false;

    private int m_startX;
    private int m_startY;
    private int m_startZ;
    private int m_endX;
    private int m_endY;
    private int m_endZ;

    private float m_stepH;
    private float m_stepV;
    private bool m_generateRequested = true;

    private HashSet<Point<int>> m_points = new();

    bool print = false;

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("RunGen"))
            m_generateRequested = true;
    }

    public override void _Ready()
    {
        m_query.CollideWithAreas = false;
        m_query.CollideWithBodies = true;        
    }

    public override void _PhysicsProcess(double delta)
    {
        if (m_generateRequested)
            Generate();
    }

    private void Generate()
    {
        m_generateRequested = false;

        m_stepH = m_width / m_numDivH;
        m_stepV = (m_maxHeight - m_minHeight) / m_numDivV;
        int halfSize = m_numDivH / 2;
        m_startX = -halfSize;
        m_startY = 0;
        m_startZ = -halfSize;
        m_endX = halfSize;
        m_endY = m_numDivV;
        m_endZ = halfSize;
        m_points.EnsureCapacity(m_numDivH * m_numDivH * m_numDivV);

        m_boxShape.Size = new(m_stepH, m_stepV, m_stepH);
        m_query.Shape = m_boxShape;
        m_query.CollisionMask = m_collisionInfoHolder.CollisionMask;

        PhysicsDirectSpaceState3D shapeState = GetWorld3D().DirectSpaceState;

        for (int x = m_startX; x < m_endX; x++)
        {            
            for (int z = m_startZ; z < m_endZ; z++)
            {
                for (int y = m_startY; y < m_endY; y++)
                {
                    Point<int> point = new(x, y, z);
                    Transform3D temp = m_query.Transform;
                    temp.Origin = ToGlobal(point);
                    m_query.Transform = temp;
                    var result = shapeState.IntersectShape(m_query, 1);
                    if (result.Count < 1)
                    {
                        m_points.Add(point);
                        if (m_drawPoints)
                            DrawDebug.Singleton.DrawSphere(ToGlobal(point), Colors.Green, -1f, 200);
                    }
                    else
                    {
                        if (m_drawPoints)
                            DrawDebug.Singleton.DrawSphere(ToGlobal(point), Colors.Red, -1f, 200);
                    }
                        
                }
            }
        }
    }

    private Godot.Vector3 ToGlobal(Point<int> point)
    {
        return new(
            point.x * m_stepH,
            (point.y * m_stepV) + m_minHeight,
            point.z * m_stepH);
    }

    private Point<int> GetClosestPoint(Godot.Vector3 worldPos)
    {
        float closestDist = float.MaxValue;
        Point<int> closestPoint = Point<int>.MaxValue;
        
        for (int x = m_startX; x < m_endX; x++)
        {
            for (int z = m_startZ; z < m_endZ; z++)
            {
                for (int y = m_startY; y < m_endY; y++)
                {
                    Point<int> point = new(x, y, z);
                    if (!m_points.Contains(point))
                        continue;

                    float distance = ToGlobal(point).DistanceSquaredTo(worldPos);
                    if (distance < closestDist)
                    {
                        closestDist = distance;
                        closestPoint = point;
                    }
                }
            }
        }        

        return closestPoint;
    }

    // Uses A*
    // Returns the path in reverse.
    public List<Godot.Vector3> GetFlightPath(Godot.Vector3 start, Godot.Vector3 end)
    {
        if (m_points.Count == 0)
        {
            Debug.PrintWarning("Navpoint generator points are empty!");
            return [];
        }

        List<Godot.Vector3> path = new();

        if (start == end)
            return path;

        Point<int> startPoint = GetClosestPoint(start);
        Point<int> endPoint = GetClosestPoint(end);
        if (print)
        {
            GD.Print("Start: ", startPoint.x, ' ', startPoint.y, ' ', startPoint.z);
            GD.Print("End: ", endPoint.x, ' ', endPoint.y, ' ', endPoint.z);
        }


        if (startPoint == endPoint)
            return path;

        PriorityQueue<Point<int>, float> openQueue = new();
        HashSet<Point<int>> openSet = new();
        HashSet<Point<int>> tracker = new();
        Dictionary<Point<int>, Point<int>> parents = new();
        Dictionary<Point<int>, float> gScore = new();
        Dictionary<Point<int>, float> fScore = new();

        gScore[startPoint] = 0;
        fScore[startPoint] = Heuristic(startPoint, endPoint);
        openSet.Add(startPoint);
        tracker.Add(startPoint);
        openQueue.Enqueue(startPoint, fScore[startPoint]);

        while (openQueue.Count > 0)
        {
            Point<int> current = openQueue.Dequeue();
            openSet.Remove(current);
            if (print)
                GD.Print(current.x, ' ', current.y, ' ', current.z);
            if (current == endPoint)
            {
                path.Add(ToGlobal(current));
                while (parents.ContainsKey(current))
                {
                    current = parents[current];
                    path.Add(ToGlobal(current));
                }
                return path;
            }

            foreach (var neighbor in GetNeighbors(current))
            {
                if (!gScore.ContainsKey(neighbor))
                    gScore[neighbor] = float.MaxValue;

                float tentativeGScore = gScore[current];

                if (tentativeGScore < gScore[neighbor])
                {
                    parents[neighbor] = current;
                    gScore[neighbor] = tentativeGScore;
                    fScore[neighbor] = tentativeGScore + Heuristic(neighbor, endPoint);
                    if (!openSet.Contains(neighbor))
                    {
                        openQueue.Enqueue(neighbor, fScore[neighbor]);
                        openSet.Add(neighbor);
                        tracker.Add(neighbor);
                    }
                }
            }
        }

        if (print)
        {
            foreach (var point in m_points)
            {
                if (point == startPoint || point == endPoint)
                    DrawDebug.Singleton.DrawSphere(ToGlobal(point), Colors.Purple, -1f, 200);
                else if (tracker.Contains(point))
                    DrawDebug.Singleton.DrawSphere(ToGlobal(point), Colors.DarkOrange, -1f, 200);
                else
                    DrawDebug.Singleton.DrawSphere(ToGlobal(point), Colors.GreenYellow, -1f, 200);
            }
        }

        print = false;

        if (path.Count == 0)
            Debug.PrintWarning("No flight path was found!");

        return path;
    }

    private List<Point<int>> GetNeighbors(Point<int> point)
    {
        List<Point<int>> result = new();
        result.EnsureCapacity(6); // I don't allow diagonals so the maximum number of neighbors is 6.

        if (!m_points.Contains(point))
            return result;

        Point<int> currentNeighbor = point;
        currentNeighbor.x -= 1;
        if (m_points.Contains(currentNeighbor))
            result.Add(currentNeighbor);

        currentNeighbor.x += 2;
        if (m_points.Contains(currentNeighbor))
            result.Add(currentNeighbor);

        currentNeighbor.x -= 1;
        currentNeighbor.z -= 1;
        if (m_points.Contains(currentNeighbor))
            result.Add(currentNeighbor);

        currentNeighbor.z += 2;
        if (m_points.Contains(currentNeighbor))
            result.Add(currentNeighbor);

        currentNeighbor.z -= 1;
        currentNeighbor.y -= 1;
        if (m_points.Contains(currentNeighbor))
            result.Add(currentNeighbor);

        currentNeighbor.y += 2;
        if (m_points.Contains(currentNeighbor))
            result.Add(currentNeighbor);

        return result;
    }

    private float Heuristic(Point<int> point, Point<int> goal)
    {
        // Euclidian distance
        return Mathf.Sqrt(((point.x - goal.x) * (point.x - goal.x)) +
               ((point.y - goal.y) * (point.y - goal.y)) +
               ((point.z - goal.z) * (point.z - goal.z)));
    }
}
