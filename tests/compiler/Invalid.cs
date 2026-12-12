static class Invalid {
    static Model Missing() => new Model();
    static Model WrongType() => new Model { Label = null, Timeout = "30" };
    static Model NonNullable() => new Model { Label = null, Endpoint = null };
    static void LateWrite(Model model) { model.Label = "late"; }
}
