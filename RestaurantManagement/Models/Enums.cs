namespace RestaurantManagement.Models
{
    public enum RoleEmploye
    {
        GERANT,
        SERVEUR,
        CUISINIER,
        CAISSIER
    }

    public enum TypeCommande
    {
        SUR_PLACE,
        A_EMPORTER
    }

    public enum StatutCommande
    {
        EN_ATTENTE,
        EN_PREPARATION,
        PRETE,
        SERVIE,
        PAYEE,
        ANNULEE
    }

    public enum StatutTable
    {
        LIBRE,
        RESERVEE,
        OCCUPEE,
        A_NETTOYER
    }

    public enum ModePaiement
    {
        ESPECES,
        CARTE_BANCAIRE,
        MOBILE
    }

    public enum StatutTache
    {
        A_FAIRE,
        EN_COURS,
        TERMINEE
    }
}
