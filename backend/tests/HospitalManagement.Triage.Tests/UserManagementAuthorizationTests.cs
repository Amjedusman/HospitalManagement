using System.Reflection;
using HospitalManagement.API.Controllers;
using Microsoft.AspNetCore.Authorization;

namespace HospitalManagement.Triage.Tests;

public sealed class UserManagementAuthorizationTests
{
    [Theory]
    [InlineData(typeof(PatientsController), nameof(PatientsController.Register), "Administrator,StaffMember")]
    [InlineData(typeof(PatientsController), nameof(PatientsController.ListPatients), "Administrator,StaffMember")]
    [InlineData(typeof(DoctorsController), nameof(DoctorsController.Register), "Administrator")]
    [InlineData(typeof(NursesController), nameof(NursesController.RegisterNurse), "Administrator")]
    [InlineData(typeof(StaffMembersController), nameof(StaffMembersController.RegisterStaffMember), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.RegisterAdministrator), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.ListUsers), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.GetUser), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.ListFacilities), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.Facility), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.FacilityDoctors), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.FacilityNurses), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.FacilityRooms), "Administrator")]
    [InlineData(typeof(AdministratorsController), nameof(AdministratorsController.SeedAvailability), "Administrator")]
    public void EndpointUsesExpectedRoles(Type controller, string actionName, string roles)
    {
        var action = controller.GetMethod(actionName)!;
        Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Equal(roles, action.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
    }
}
