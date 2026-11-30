#nullable enable
namespace TestSetup.Aliases.Injectables
{

public interface IGrandparentInterface { }

public interface IParentInterface : IGrandparentInterface { }

public interface IExtraInterface1 { }

public interface IExtraInterface2 { }

public interface IExtraInterface3 { }

public interface IExtraInterface4 { }

public class AncestorClass { }

public class GreatGrandparentClass : AncestorClass { }

public class GrandparentClass : GreatGrandparentClass { }

public class ParentClass : GrandparentClass { }

public class DerivedClass : ParentClass, IParentInterface, IExtraInterface1, IExtraInterface2, IExtraInterface3, IExtraInterface4 { }

public class OtherDerivedClass : IParentInterface { }
}
