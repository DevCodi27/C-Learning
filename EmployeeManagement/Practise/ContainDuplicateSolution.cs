namespace EmployeeManagement.Practise;
public class Soultion
{
    public static bool ContainDuplicate(int[] nums)
    {
        ArgumentNullException.ThrowIfNull(nums);
        var seen = new HashSet<int>(nums.Length);

        foreach (int num in nums)
        {
            if(!seen.Add(num))
            {
                return true;
            }
        }
        return false;
    }

    public static void RunDemo()                                                                                                                             
    {                                                                                                                                                        
        int[] nums = [1, 2, 3, 4, 5, 6, 2, 3, 1];                                                                                                            
        bool isDuplicate = ContainDuplicate(nums);                                                                                                          
        Console.WriteLine($"Contains duplicate: {isDuplicate}");                                                                                             
    }
}
