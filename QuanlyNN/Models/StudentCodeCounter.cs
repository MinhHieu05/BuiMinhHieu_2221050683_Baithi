namespace QuanlyNN.Models;

public class StudentCodeCounter
{
    public int Id { get; set; }
    public int EnrollmentYear { get; set; }
    public int TrainingSystemId { get; set; }
    public TrainingSystem? TrainingSystem { get; set; }
    public int MajorId { get; set; }
    public Major? Major { get; set; }
    public int LastSequence { get; set; }
}
