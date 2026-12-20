using BestSecret.Settings.Models;
using BestSecret.Settings.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Settings.Implementation.Queries;

internal sealed class GetStoreSettingsQuery(IBestSecretSingleOrDefaultQuery<StoreSettingsModel> query) : IGetStoreSettingsQuery
{
    private const string Sql = """
        SELECT s.whatsapp_number AS "WhatsappNumber",
               s.phone_display AS "PhoneDisplay",
               s.email AS "Email",
               s.address_az AS "AddressAz",
               s.address_en AS "AddressEn",
               s.instagram_url AS "InstagramUrl",
               s.facebook_url AS "FacebookUrl",
               s.tiktok_url AS "TiktokUrl",
               s.currency_code AS "CurrencyCode"
        FROM store_settings s
        WHERE s.id = 1
        """;

    public Task<StoreSettingsModel?> QueryAsync() => query.QueryAsync(Sql);
}
