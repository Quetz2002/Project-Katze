using Godot;

public partial class RanuraDestino : ColorRect
{
    // Declaramos una señal que enviaremos al script principal de Bianca
    // Pasaremos dos datos: qué slot se actualizó y qué arma se equipó
    [Signal]
    public delegate void ArmaAsignadaEventHandler(int numeroSlot, string tipoArma);

    [Signal]
    public delegate void SlotConfirmadoConMandoEventHandler(RanuraDestino ranura);

    [Export]
    public int NumeroSlot { get; set; } = 1; // Para saber si es el Quick Slot 1 o el 2

    public override void _Ready()
    {
        FocusEntered += () => Modulate = new Color(1.5f, 1.5f, 1.5f);
        FocusExited += () => Modulate = new Color(1.0f, 1.0f, 1.0f);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            EmitSignal(SignalName.SlotConfirmadoConMando, this);
            AcceptEvent();
        }
    }

    public void AsignarArma(string idArma, Color colorOrigen)
    {
        this.Color = colorOrigen;
        GD.Print("Objeto asignado en Slot ", NumeroSlot, ": ", idArma);
        EmitSignal(SignalName.ArmaAsignada, NumeroSlot, idArma);
    }

    // 2. Godot pregunta: "¿Es válido soltar esto que traigo aquí?"
    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        // Solo permitimos soltar si los datos vienen en el formato de diccionario que creamos
        if (data.VariantType == Variant.Type.Dictionary)
        {
            var dict = data.AsGodotDictionary();
            if (dict.ContainsKey("id"))
            {
                // Solo aceptamos armas en los Quick Slots, las curas se rechazan
                string id = dict["id"].AsString();
                return id == "fuego" || id == "melee";
            }
        }
        return false;
    }

    // Se ejecuta cuando el jugador suelta el clic sobre esta ranura
    public override void _DropData(Vector2 atPosition, Vector2 atPosition, Variant data)
    {
        var dict = data.AsGodotDictionary();
        AsignarArma(dict["id"].AsString(), dict["color_origen"].AsColor());
    }
}
