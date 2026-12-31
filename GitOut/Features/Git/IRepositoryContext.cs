namespace GitOut.Features.Git;

public interface IRepositoryContext
{
    IGitRepository Repository { get; }
}
