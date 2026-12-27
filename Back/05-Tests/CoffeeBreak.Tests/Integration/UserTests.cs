using System.Net;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class UserTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Grava_o_celular_que_e_opcional()
    {
        var request = UserData($"{Unique("celular")}@teste.com", password: "Senha@123");
        request.MobilePhone = " (11) 91234-5678 ";
        var id = await Admin.Create("api/users", request);
        Assert.Equal("(11) 91234-5678", (await Admin.Get<UserResponse>($"api/users/{id}")).MobilePhone);

        request.Password = null;
        request.MobilePhone = "";
        await Admin.Put($"api/users/{id}", await Versioned(request, id));
        Assert.Null((await Admin.Get<UserResponse>($"api/users/{id}")).MobilePhone);

        request.MobilePhone = "1234";
        await Admin.Put($"api/users/{id}", await Versioned(request, id), HttpStatusCode.BadRequest);
    }
}
