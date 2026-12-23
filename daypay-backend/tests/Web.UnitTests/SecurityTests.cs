using DayPay.Web.DayPay;
using NUnit.Framework;
using Shouldly;

namespace DayPay.Web.UnitTests;

public sealed class SecurityTests
{
    [Test]
    public void FacebookStateAndCompletionCodeAreSingleUse()
    {
        var store = new FacebookFlowStore();
        var state = store.AddState("login", null, "proof");
        var pending = store.TakeState(state);
        pending.ShouldNotBeNull();
        store.TakeState(state).ShouldBeNull();

        var code = store.AddCode("login", null, "proof", "fb-user", "Worker");
        store.TakeCode(code, "wrong").ShouldBeNull();
        store.TakeCode(code, "proof").ShouldNotBeNull();
        store.TakeCode(code, "proof").ShouldBeNull();
    }

    [Test]
    public void LoginLimiterBlocksAfterFiveFailures()
    {
        var limiter = new LoginLimiter();
        const string key = "user|127.0.0.1";
        for (var i = 0; i < 5; i++) limiter.Fail(key);
        limiter.IsBlocked(key).ShouldBeTrue();
        limiter.Success(key);
        limiter.IsBlocked(key).ShouldBeFalse();
    }

    [Test]
    public void PasswordPolicyRejectsWeakAndMatchingPasswords()
    {
        Should.Throw<ApiFailure>(() => PasswordPolicy.Validate("12345678", "worker"));
        Should.Throw<ApiFailure>(() => PasswordPolicy.Validate("worker123", "worker123"));
        Should.Throw<ApiFailure>(() => PasswordPolicy.Validate("short", "worker"));
        Should.NotThrow(() => PasswordPolicy.Validate("G7!winter#2026", "worker"));
    }
}
