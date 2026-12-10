using Godot;

public partial class EstacionCheckpoint : Area3D
{
	[Export]
	public string NombreEstacion { get; set; } = "Estación Segura — El Rosario";

	private Bianca _biancaEnRango;
	private Label3D _avisoLabel;

	public override void _Ready()
	{
		_avisoLabel = GetNode<Label3D>("AvisoLabel");
		_avisoLabel.Visible = false;
	}

	public void OnBodyEntered(Node3D body)
	{
		if (body is Bianca bianca)
		{
			_biancaEnRango = bianca;
			_avisoLabel.Text = "[E / X] Descansar — " + NombreEstacion;
			_avisoLabel.Visible = true;
		}
	}

	public void OnBodyExited(Node3D body)
	{
		if (body == _biancaEnRango)
		{
			_biancaEnRango = null;
			_avisoLabel.Visible = false;
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_biancaEnRango != null && !_biancaEnRango.InventarioAbierto && @event.IsActionPressed("interact") && !@event.IsEcho())
		{
			_biancaEnRango.DescansarEnCheckpoint(GlobalPosition);
		}
	}
}
