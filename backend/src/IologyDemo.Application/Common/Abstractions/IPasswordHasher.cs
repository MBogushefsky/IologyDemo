namespace IologyDemo.Application.Common.Abstractions;

public interface IPasswordHasher
{
    public string Hash(string plaintextPassword);
    public bool Verify(string plaintextPassword, string hashedPassword);
}
