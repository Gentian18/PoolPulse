using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Zwemclub.Identity
{
    public class WachtwoordResetTokenOptions : DataProtectionTokenProviderOptions
    {
        public WachtwoordResetTokenOptions() => Name = "WachtwoordReset";
    }

    public class WachtwoordResetTokenProvider<TUser> : DataProtectorTokenProvider<TUser> where TUser : class
    {
        public WachtwoordResetTokenProvider(IDataProtectionProvider dataProtectionProvider,
            IOptions<WachtwoordResetTokenOptions> options,
            ILogger<DataProtectorTokenProvider<TUser>> logger)
            : base(dataProtectionProvider, options, logger) { }
    }
}
