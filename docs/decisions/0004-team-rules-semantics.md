# 0004 - Team rules: how the written rules are interpreted

Date: 2027-01-01. Status: proposed (to be confirmed by the owner). Complements 0003.

The written rules leave some cases open. This record lists how `LolTeam.Core` reads them, so that each reading can be confirmed or changed.

## Places
- 10 places: 5 players, 2 substitutes, 1 coach, 2 co-coaches. A member holds at most one place.
- Emptying a place keeps the member in the team without a place (it does not remove the member).
- Only players and substitutes count as participants of a game; coaches never do.

## Activity
- A member is active when connected within the last 14 days; exactly 14 days still counts as active.

## Vacation of the captain
- One vacation state per team (the captain's). It lasts 21 days and can be renewed twice, so 63 days at most. A renewal must be asked before the current period ends.
- A period that is not renewed ends by itself at its end date; that date starts the 30 day cooldown, exactly as an early end does.
- The next vacation can start exactly 30 days after the end of the previous one.

## Inactivity delay and vote
- A vote can open when the captain has been inactive for at least 14 days, and not while a vacation runs.
- During the 30 days that follow a vacation the delay is 7 days.
- The vote has one candidate (a member other than the captain), lasts 7 days, and the electorate is frozen when it opens: the active members except the captain. The opener must be in the electorate.
- A voter votes once, yes or no, and cannot change it.
- The candidate is elected as soon as more than half of the electorate voted yes.
- A tie is a rejection: the vote is rejected as soon as, even if every remaining voter said yes, more than half cannot be reached.
- If the period ends without a majority and without a certain rejection (not enough voters), the vote is `Expired`. In both cases the captain stays.
- If the captain connects again after the vote opened, the vote is `Cancelled`.

## Games
- A game belongs to the team when exactly the five players of one side are players or substitutes of the team.
- A remake is a game shorter than 5 minutes (exactly 5 minutes is not a remake) or one ended by an early surrender.

## Regional routing
- Platform to region follows Riot's routing values (Europe: EUW1, EUN1, TR1, RU, ME1; Americas: NA1, BR1, LA1, LA2; Asia: KR, JP1; SEA: OC1, SG2, TW2, VN2, PH2, TH2).
  Riot merged TH2 and PH2 into SG2; the values stay in the enumeration for existing accounts.
