using BestSecret.Admins.Implementation.Passwords;

namespace BestSecret.Admins.Tests.Passwords;

public sealed class AdminPasswordHasherTests
{
    private readonly AdminPasswordHasher _hasher = new();

    [Fact]
    public void Hash_then_verify_is_true()
    {
        var hash = _hasher.Hash("correct horse battery");

        Assert.True(_hasher.Verify(hash, "correct horse battery"));
    }

    [Fact]
    public void Wrong_password_is_false()
    {
        var hash = _hasher.Hash("correct horse battery");

        Assert.False(_hasher.Verify(hash, "wrong horse battery"));
    }

    [Fact]
    public void Two_hashes_of_the_same_password_differ()
    {
        Assert.NotEqual(_hasher.Hash("same-password-1"), _hasher.Hash("same-password-1"));
    }

    [Fact]
    public void Hash_is_not_the_plain_password()
    {
        Assert.NotEqual("same-password-1", _hasher.Hash("same-password-1"));
    }
}
