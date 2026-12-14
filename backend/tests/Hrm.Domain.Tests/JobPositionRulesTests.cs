using Hrm.Domain.Employees;

namespace Hrm.Domain.Tests;

public sealed class JobPositionRulesTests
{
    [Fact]
    public void Code_is_immutable_when_name_or_description_changes()
    {
        var position = new JobPosition(Guid.NewGuid(), "eng-01", "Kỹ sư", "Chức vụ kỹ thuật");

        position.Update("Kỹ sư cao cấp", "Mô tả mới");

        Assert.Equal("ENG-01", position.Code);
        Assert.Equal("Kỹ sư cao cấp", position.Name);
        Assert.Equal("Mô tả mới", position.Description);
    }

    [Fact]
    public void Inactivate_and_reactivate_use_explicit_states()
    {
        var position = new JobPosition(Guid.NewGuid(), "HR-01", "Chuyên viên HR", null);

        position.Inactivate();
        Assert.False(position.IsActive);
        position.Reactivate();
        Assert.True(position.IsActive);
    }
}
