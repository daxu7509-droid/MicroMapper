using MicroMapper;

var source = new Customer("Ada", 36);
var result = CustomerMaps.ToDto(source);

if (result.DisplayName != "Ada" || result.Age != 36 || result.Note != "created by destination")
    return 1;

Console.WriteLine($"{result.DisplayName}, {result.Age}, {result.Note}");
return 0;

public sealed class Customer(string name, int age)
{
    public string Name { get; } = name;
    public int Age { get; } = age;
}

public sealed class CustomerDto(string displayName, int age)
{
    public string DisplayName { get; } = displayName;
    public int Age { get; } = age;
    public string Note { get; } = "created by destination";
}

[Mapper]
public static partial class CustomerMaps
{
    [MapProperty(nameof(Customer.Name), nameof(CustomerDto.DisplayName))]
    [MapIgnore(nameof(CustomerDto.Note))]
    public static partial CustomerDto ToDto(Customer source);
}
