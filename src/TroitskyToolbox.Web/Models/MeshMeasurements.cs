namespace TroitskyToolbox.Web.Models;

/// <summary>Measurements of the tessellated model, in mm (see wwwroot/js/stepMeasure.js),
/// plus the grid cell size stepViewer.js chose for the scene (SR-MA-2).</summary>
public sealed record MeshMeasurements(
    double[] Min,
    double[] Max,
    double[] Size,
    double VolumeMm3,
    double SurfaceAreaMm2,
    double[] Centroid,
    int Triangles,
    int Vertices,
    int Meshes,
    bool Closed,
    double GridCellMm);
