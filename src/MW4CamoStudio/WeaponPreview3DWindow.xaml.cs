using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace MW4CamoStudio;

public partial class WeaponPreview3DWindow : Window
{
    private readonly string _texturePath;
    private readonly string _camoName;
    private readonly AxisAngleRotation3D _yaw = new(new Vector3D(0, 1, 0), -18);
    private readonly AxisAngleRotation3D _pitch = new(new Vector3D(1, 0, 0), -5);
    private readonly PerspectiveCamera _camera = new();
    private ModelVisual3D? _weaponVisual;
    private Point _lastMousePosition;
    private bool _dragging;
    private double _cameraDistance = 7.4;

    public WeaponPreview3DWindow(string texturePath, string camoName)
    {
        InitializeComponent();
        _texturePath = texturePath;
        _camoName = camoName;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        CamoNameText.Text = _camoName;
        TextureNameText.Text = _camoName;
        TryLoadTexturePreview();
        BuildWeapon();
        ResetCamera();
    }

    private void TryLoadTexturePreview()
    {
        try
        {
            var bitmap = LoadBitmap(_texturePath);
            CamoImage.Source = bitmap;
        }
        catch
        {
            CamoImage.Source = null;
        }
    }

    private static BitmapImage LoadBitmap(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(Path.GetFullPath(path), UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void BuildWeapon()
    {
        var model = new Model3DGroup();
        model.Children.Add(new AmbientLight(Color.FromRgb(105, 112, 120)));
        model.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-1.5, -2.5, -3.5)));
        model.Children.Add(new DirectionalLight(Color.FromRgb(115, 145, 175), new Vector3D(2, 1, 2)));

        var dark = MaterialFromColor(Color.FromRgb(35, 43, 50));
        var metal = MaterialFromColor(Color.FromRgb(73, 82, 89));
        var black = MaterialFromColor(Color.FromRgb(17, 22, 27));
        var detail = MaterialFromColor(Color.FromRgb(105, 113, 119));

        Material camoMaterial;
        try
        {
            var texture = new ImageBrush(LoadBitmap(_texturePath))
            {
                Stretch = Stretch.Fill,
                TileMode = TileMode.None
            };
            texture.Freeze();
            camoMaterial = new DiffuseMaterial(texture);
        }
        catch
        {
            camoMaterial = MaterialFromColor(Color.FromRgb(87, 105, 67));
        }

        // Stock and recoil pad.
        model.Children.Add(Box(-2.45, -0.18, -0.18, -1.22, 0.18, 0.18, dark));
        model.Children.Add(Box(-2.62, -0.23, -0.20, -2.43, 0.23, 0.20, black));
        model.Children.Add(Box(-1.36, -0.12, -0.21, -1.12, 0.25, 0.21, metal));

        // Main receiver: imported image is mapped onto each receiver face.
        model.Children.Add(Box(-1.25, -0.13, -0.25, 0.48, 0.28, 0.25, camoMaterial));
        model.Children.Add(Box(-1.18, 0.27, -0.22, 0.50, 0.39, 0.22, dark));
        model.Children.Add(Box(-0.92, -0.17, -0.275, -0.70, -0.13, 0.275, detail));

        // Handguard, barrel, muzzle.
        model.Children.Add(Box(0.48, -0.10, -0.22, 1.73, 0.22, 0.22, camoMaterial));
        model.Children.Add(Box(1.72, 0.015, -0.095, 2.52, 0.15, 0.095, metal));
        model.Children.Add(Box(2.48, -0.015, -0.14, 2.72, 0.18, 0.14, black));

        // Top rail and simple optic.
        model.Children.Add(Box(-0.95, 0.39, -0.12, 1.68, 0.47, 0.12, black));
        for (var x = -0.82; x < 1.55; x += 0.19)
            model.Children.Add(Box(x, 0.47, -0.075, x + 0.10, 0.51, 0.075, metal));
        model.Children.Add(Box(-0.55, 0.49, -0.16, -0.10, 0.60, 0.16, black));
        model.Children.Add(Box(-0.47, 0.60, -0.12, -0.18, 0.91, 0.12, metal));
        model.Children.Add(Box(-0.43, 0.89, -0.15, -0.22, 0.96, 0.15, black));

        // Magazine, pistol grip, trigger guard and foregrip.
        model.Children.Add(Box(-0.12, -0.78, -0.14, 0.43, -0.14, 0.14, dark));
        model.Children.Add(Box(-0.78, -0.78, -0.14, -0.43, -0.13, 0.14, black));
        model.Children.Add(Box(-0.42, -0.36, -0.13, -0.10, -0.31, 0.13, black));
        model.Children.Add(Box(0.94, -0.52, -0.13, 1.20, -0.10, 0.13, black));
        model.Children.Add(Box(0.93, -0.56, -0.17, 1.21, -0.49, 0.17, metal));

        // Receiver and handguard surface details.
        for (var x = 0.65; x < 1.62; x += 0.22)
        {
            model.Children.Add(Box(x, -0.02, -0.245, x + 0.10, 0.06, -0.22, black));
            model.Children.Add(Box(x, -0.02, 0.22, x + 0.10, 0.06, 0.245, black));
        }

        // Small control and selector details.
        model.Children.Add(Box(-0.83, 0.02, -0.282, -0.60, 0.08, -0.25, metal));
        model.Children.Add(Box(-0.30, -0.02, -0.285, -0.20, 0.05, -0.25, black));
        model.Children.Add(Box(0.30, 0.03, -0.285, 0.36, 0.10, -0.25, detail));

        _weaponVisual = new ModelVisual3D { Content = model };
        var transform = new Transform3DGroup();
        transform.Children.Add(new RotateTransform3D(_pitch));
        transform.Children.Add(new RotateTransform3D(_yaw));
        _weaponVisual.Transform = transform;
        WeaponViewport.Children.Add(_weaponVisual);
    }

    private static Material MaterialFromColor(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return new DiffuseMaterial(brush);
    }

    private static GeometryModel3D Box(
        double x0, double y0, double z0,
        double x1, double y1, double z1,
        Material material)
    {
        var mesh = new MeshGeometry3D();

        void AddFace(Point3D p0, Point3D p1, Point3D p2, Point3D p3, Vector3D normal)
        {
            var first = mesh.Positions.Count;
            mesh.Positions.Add(p0);
            mesh.Positions.Add(p1);
            mesh.Positions.Add(p2);
            mesh.Positions.Add(p3);
            for (var i = 0; i < 4; i++)
                mesh.Normals.Add(normal);
            mesh.TextureCoordinates.Add(new Point(0, 1));
            mesh.TextureCoordinates.Add(new Point(1, 1));
            mesh.TextureCoordinates.Add(new Point(1, 0));
            mesh.TextureCoordinates.Add(new Point(0, 0));
            mesh.TriangleIndices.Add(first);
            mesh.TriangleIndices.Add(first + 1);
            mesh.TriangleIndices.Add(first + 2);
            mesh.TriangleIndices.Add(first);
            mesh.TriangleIndices.Add(first + 2);
            mesh.TriangleIndices.Add(first + 3);
        }

        // Front (+Z), back (-Z), top (+Y), bottom (-Y), left (-X), right (+X).
        AddFace(new Point3D(x0, y0, z1), new Point3D(x1, y0, z1),
                new Point3D(x1, y1, z1), new Point3D(x0, y1, z1), new Vector3D(0, 0, 1));
        AddFace(new Point3D(x1, y0, z0), new Point3D(x0, y0, z0),
                new Point3D(x0, y1, z0), new Point3D(x1, y1, z0), new Vector3D(0, 0, -1));
        AddFace(new Point3D(x0, y1, z0), new Point3D(x0, y1, z1),
                new Point3D(x1, y1, z1), new Point3D(x1, y1, z0), new Vector3D(0, 1, 0));
        AddFace(new Point3D(x0, y0, z1), new Point3D(x0, y0, z0),
                new Point3D(x1, y0, z0), new Point3D(x1, y0, z1), new Vector3D(0, -1, 0));
        AddFace(new Point3D(x0, y0, z0), new Point3D(x0, y0, z1),
                new Point3D(x0, y1, z1), new Point3D(x0, y1, z0), new Vector3D(-1, 0, 0));
        AddFace(new Point3D(x1, y0, z1), new Point3D(x1, y0, z0),
                new Point3D(x1, y1, z0), new Point3D(x1, y1, z1), new Vector3D(1, 0, 0));

        mesh.Freeze();
        return new GeometryModel3D(mesh, material) { BackMaterial = material };
    }

    private void ResetCamera()
    {
        _yaw.Angle = -18;
        _pitch.Angle = -5;
        _cameraDistance = 7.4;
        WeaponCamera.Position = new Point3D(0, 2.2, _cameraDistance);
        WeaponCamera.LookDirection = new Vector3D(0, -0.28, -_cameraDistance);
    }

    private void ResetCameraButton_Click(object sender, RoutedEventArgs e) => ResetCamera();

    private void WeaponViewport_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragging = true;
        _lastMousePosition = e.GetPosition(WeaponViewport);
        WeaponViewport.CaptureMouse();
        Cursor = Cursors.SizeAll;
    }

    private void WeaponViewport_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragging = false;
        WeaponViewport.ReleaseMouseCapture();
        Cursor = Cursors.Arrow;
    }

    private void WeaponViewport_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging || e.LeftButton != MouseButtonState.Pressed)
            return;

        var current = e.GetPosition(WeaponViewport);
        var delta = current - _lastMousePosition;
        _lastMousePosition = current;

        _yaw.Angle += delta.X * 0.7;
        _pitch.Angle = Math.Clamp(_pitch.Angle + delta.Y * 0.55, -65, 65);
    }

    private void WeaponViewport_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        _cameraDistance = Math.Clamp(_cameraDistance - (e.Delta / 120.0) * 0.45, 4.8, 11.5);
        WeaponCamera.Position = new Point3D(0, 2.2, _cameraDistance);
        WeaponCamera.LookDirection = new Vector3D(0, -0.28, -_cameraDistance);
    }
}