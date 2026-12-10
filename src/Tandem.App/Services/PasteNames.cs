namespace Tandem.App.Services;

/// <summary>Имена для копии, вставленной в ту же папку: «имя — копия.ext», «имя — копия (2).ext».</summary>
public static class PasteNames
{
    /// <summary>
    /// Делит имя на часть, к которой дописывается « — копия», и хвост, который остаётся в конце.
    /// Для «a.txt» это («a», «.txt»): копия получит имя «a — копия.txt».
    /// </summary>
    /// <param name="name">Имя файла или папки без пути.</param>
    /// <param name="isDirectory">Папка: у неё точка в имени — не расширение.</param>
    public static (string Stem, string Extension) SplitForCopy(string name, bool isDirectory)
    {
        // Временное правило координатора, пока владелец проекта не задал своё: резать по последней точке;
        // у папки и у имени, начинающегося с единственной точки («.gitignore»), расширения нет.
        var dot = name.LastIndexOf('.');
        return isDirectory || dot <= 0 ? (name, "") : (name[..dot], name[dot..]);
    }
}
