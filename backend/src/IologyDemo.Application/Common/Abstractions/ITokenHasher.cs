namespace IologyDemo.Application.Common.Abstractions;

public interface ITokenHasher
{
    public string Hash(string token);
}
