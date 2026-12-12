namespace RazorSchool.Web.Data;

/// <summary>
/// Maximum lengths shared by the database schema and the form validation attributes,
/// so the two can never disagree.
/// </summary>
public static class Limits
{
    public const int CourseTitle = 100;
    public const int CourseSummary = 300;
    public const int CourseDescription = 4000;
    public const int PersonName = 100;
    public const int Email = 256;
    public const int Subject = 150;
    public const int MessageBody = 2000;
    public const int FileName = 255;
    public const int FileDescription = 200;
}
