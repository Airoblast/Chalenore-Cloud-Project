INSERT INTO Rules (
    CategoryID, RuleName, RuleKey, RuleType, 
    ComparisonField, ComparisonOperator, ComparisonValue, 
    FailureAction, FailureReason, IsActive
) VALUES (
    3, 
    'More than 2 open adverse accounts', 
    'OPEN_ADVERSE_ACCOUNTS_GREATER_THAN_2', 
    'Comparison', 
    'ADVERSE_CODE_DESC and CURRENT_BAL', 
    '>', 
    '2', 
    'Decline', 
    'Declined: Customer has more than 2 open accounts showing Handed over or Written off.', 
    1
);
