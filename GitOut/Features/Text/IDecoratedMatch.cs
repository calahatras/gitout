using System.Windows.Documents;
using System.Windows.Media;

namespace GitOut.Features.Text;

public interface IDecoratedMatch
{
    Run Apply(string line);
    (string Text, Brush? Foreground) GetToken(string line);
}
