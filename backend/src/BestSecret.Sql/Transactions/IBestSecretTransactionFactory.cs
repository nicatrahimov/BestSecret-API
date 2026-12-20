namespace BestSecret.Sql.Transactions;

public interface IBestSecretTransactionFactory
{
    Task<IBestSecretTransaction> BeginAsync();
}
