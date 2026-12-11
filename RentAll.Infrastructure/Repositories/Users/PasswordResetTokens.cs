using Microsoft.Data.SqlClient;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Users
{
    public partial class UserRepository
    {
        #region Selects
        public async Task<PasswordResetToken?> GetPasswordResetTokenByTokenHashAsync(string tokenHash)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<PasswordResetTokenEntity>("User.PasswordResetToken_GetByTokenHash", new
            {
                TokenHash = tokenHash
            });

            if (res == null || !res.Any())
                return null;

            return ConvertEntityToModel(res.FirstOrDefault()!);
        }
        #endregion

        #region Creates
        public async Task<PasswordResetToken> CreatePasswordResetTokenAsync(PasswordResetToken passwordResetToken)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<PasswordResetTokenEntity>("User.PasswordResetToken_Add", new
            {
                UserId = passwordResetToken.UserId,
                TokenHash = passwordResetToken.TokenHash,
                ExpiresOn = passwordResetToken.ExpiresOn,
                RequestIp = passwordResetToken.RequestIp
            });

            if (res == null || !res.Any())
                throw new Exception("PasswordResetToken not created");

            return ConvertEntityToModel(res.FirstOrDefault()!);
        }
        #endregion

        #region Updates
        public async Task<bool> MarkPasswordResetTokenUsedAsync(Guid passwordResetTokenId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var updated = await db.DapperProcQueryScalarAsync<int>("User.PasswordResetToken_MarkUsed", new
            {
                PasswordResetTokenId = passwordResetTokenId
            });

            return updated == 1;
        }
        #endregion

        private PasswordResetToken ConvertEntityToModel(PasswordResetTokenEntity e)
        {
            return new PasswordResetToken
            {
                PasswordResetTokenId = e.PasswordResetTokenId,
                UserId = e.UserId,
                TokenHash = e.TokenHash,
                ExpiresOn = e.ExpiresOn,
                UsedOn = e.UsedOn,
                RequestIp = e.RequestIp,
                CreatedOn = e.CreatedOn
            };
        }
    }
}
