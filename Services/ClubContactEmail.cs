namespace Zwemclub.Services;

public static class ClubContactEmail
{
    public static async Task<string?> BepaalAsync(ZwemclubContext context, string? ingesteldeWaarde)
    {
        // Een bestaande parameter, ook een lege, is een bewuste keuze van de voorzitter.
        if (ingesteldeWaarde != null) return ingesteldeWaarde;

        // Zolang er nog geen clubadres is ingesteld, blijft de oude contactpagina werken.
        return await context.Users.AsNoTracking().Where(g => g.Id == "zwemclub-voorzitter")
            .Select(g => g.Email).FirstOrDefaultAsync();
    }
}
