namespace AssetManager.Application.Calculos;

/// <summary>
/// Reglas de cálculo de la maqueta de depreciación. La depreciación anual es
/// (valor de adquisición − valor residual) ÷ años de vida útil; la tasa se
/// mantiene fija en <see cref="TasaPredeterminada"/> y el tipo en
/// <see cref="TipoAnual"/>.
/// </summary>
public static class DepreciacionCalculadora
{
    public const decimal TasaPredeterminada = 1m;

    public const string TipoAnual = "Anual";

    public const string MetodoLineaRecta = "Línea recta";

    /// <summary>
    /// Depreciación anual en línea recta: (valor de adquisición − valor
    /// residual) ÷ años de vida útil. Devuelve <c>null</c> cuando faltan los
    /// datos o no queda nada por depreciar.
    /// </summary>
    public static decimal? CalcularDepreciacionAnual(
        decimal? valorAdquisicion,
        decimal? valorResidual,
        int? aniosVidaUtil)
    {
        if (!valorAdquisicion.HasValue
            || !aniosVidaUtil.HasValue
            || aniosVidaUtil.Value <= 0)
        {
            return null;
        }

        var depreciable = valorAdquisicion.Value - (valorResidual ?? 0m);

        if (depreciable <= 0)
        {
            return null;
        }

        return Math.Round(
            depreciable / aniosVidaUtil.Value,
            2,
            MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Valor residual: el porcentaje del costo que se recupera al final de la
    /// vida útil. Se calcula solo a partir del costo y el porcentaje capturado.
    /// </summary>
    public static decimal? CalcularValorResidual(
        decimal? valorAdquisicion,
        decimal porcentajeResidual)
    {
        if (!valorAdquisicion.HasValue || porcentajeResidual < 0)
        {
            return null;
        }

        return Math.Round(
            valorAdquisicion.Value * porcentajeResidual / 100m,
            2,
            MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Años de vida útil completos transcurridos entre la fecha de inicio y la
    /// fecha final, redondeados hacia abajo. Devuelve <c>null</c> cuando falta
    /// alguna de las dos fechas y <c>0</c> cuando la final no es posterior al
    /// inicio (la validación rechaza ese caso).
    /// </summary>
    public static int? CalcularAniosVidaUtil(DateTime? fechaInicio, DateTime? fechaFinal)
    {
        if (!fechaInicio.HasValue || !fechaFinal.HasValue)
        {
            return null;
        }

        var inicio = fechaInicio.Value.Date;
        var final = fechaFinal.Value.Date;

        var anios = final.Year - inicio.Year;

        // Si el aniversario aún no se cumple, no cuenta el año completo.
        if (inicio.AddYears(anios).Date > final)
        {
            anios--;
        }

        return Math.Max(anios, 0);
    }
}
